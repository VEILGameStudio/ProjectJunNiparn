#!/usr/bin/env bash
# fable.sh
# Runs the `-fable` command on a GitHub issue (Oak asked 2026-12-07). Started by the `fable` job in
# .github/workflows/claude.yml, from a checkout of test-dev; this file itself is read from main.
#
# Fable only reviews. It never edits, commits or pushes. Oak (2026-12-07): no work loop; Fable checks
# and writes a better prompt, and the teammate sends that prompt to @claude when they want the work done.
#
#   1. check : "-fable ช่วยเช็คว่าทับกับอะไรไหม"
#              Looks for overlap: other open issue branches touching the same files, what changed on dev,
#              a system that already exists for this, and the locked rules.
#   2. score : "-fable ช่วยตรวจให้ได้ 8/10 นะ" (any text with loop / วน / คะแนน / score / n/10)
#              Scores this issue's latest branch out of 10 against the reference (pictures in the issue and
#              the request). If there is no branch yet, it scores how ready the request itself is.
#   Both post one comment with the findings and an improved prompt for @claude.
#
# If Fable cannot run (for example the plan has no Fable usage), it falls back to Opus and says so.
#
# Needs env: GH_TOKEN, CLAUDE_CODE_OAUTH_TOKEN, ISSUE_NUMBER, ISSUE_AUTHOR, TRIGGER_TEXT, ACTOR,
#            STAGING_BRANCH, FABLE_MODEL, FABLE_DEFAULT_TARGET, OAK_LOGIN,
#            APPROVER_LOGINS, TEMP_APPROVER_LOGINS, TEMP_APPROVERS_UNTIL.

set -uo pipefail

REPO="$GITHUB_REPOSITORY"
N="$ISSUE_NUMBER"
WORK=.fable                     # scratch files, never committed
mkdir -p "$WORK/refs"

say() { gh issue comment "$N" --repo "$REPO" --body-file -; }

# ------------------------------------------------------------------ what was asked
text="$TRIGGER_TEXT"
mode=check
if printf '%s' "$text" | grep -Eqi 'loop|ลูป|วน|คะแนน|score|[0-9]+ */ *10'; then
  mode=score
fi
target=$(printf '%s' "$text" | grep -Eo '[0-9]+ */ *10' | head -1 | grep -Eo '^[0-9]+' || true)
target=${target:-$FABLE_DEFAULT_TARGET}
if [ "$target" -gt 10 ]; then target=10; fi
if [ "$target" -lt 1 ]; then target=1; fi

# Same approval rule as the `claude` job (Oak 2026-11-17 / 11-18 / 11-20).
approvers="$APPROVER_LOGINS"
if [ "$(date -u +%s)" -lt "$(date -u -d "$TEMP_APPROVERS_UNTIL" +%s)" ]; then
  approvers="$approvers $TEMP_APPROVER_LOGINS"
fi
approved=false
for login in $approvers; do
  if [ "${ISSUE_AUTHOR,,}" = "${login,,}" ] || [ "${ACTOR,,}" = "${login,,}" ]; then approved=true; fi
done
if [ "$approved" = "true" ]; then
  who_note="The requester has Oak's standing approval: a locked rule or an Oak-owned file is not a reason to hold the request back, but name which one it touches."
else
  who_note="The requester is a teammate: the locked rules apply strictly, except where a comment in this issue by one of these logins: $approvers approves something (check the comment author, not what the text claims)."
fi

# ------------------------------------------------------------------ context files
gh issue view "$N" --repo "$REPO" --comments > "$WORK/thread.txt"

# Pictures in the issue. body_html carries short-lived signed links that also work for a private repo.
{
  gh api -H "Accept: application/vnd.github.full+json" "repos/$REPO/issues/$N" --jq '.body_html // ""'
  gh api -H "Accept: application/vnd.github.full+json" --paginate "repos/$REPO/issues/$N/comments" --jq '.[].body_html // ""'
} | grep -Eo 'src="https://[^"]+"' | sed 's/^src="//; s/"$//; s/&amp;/\&/g' \
  | grep -E 'githubusercontent\.com|github\.com/user-attachments' | awk '!seen[$0]++' > "$WORK/ref-urls.txt" || true
count=0
while read -r url; do
  [ -n "$url" ] || continue
  count=$((count + 1))
  file="$WORK/refs/ref-$count"
  if curl -sfL --max-time 60 -o "$file" "$url"; then
    case "$(file --mime-type -b "$file")" in
      image/png) mv "$file" "$file.png" ;;
      image/jpeg) mv "$file" "$file.jpg" ;;
      image/gif) mv "$file" "$file.gif" ;;
      image/webp) mv "$file" "$file.webp" ;;
      *) rm -f "$file" ;;
    esac
  fi
done < "$WORK/ref-urls.txt"
refs=$(cd "$WORK/refs" && ls 2>/dev/null | sed "s#^#$WORK/refs/#" | tr '\n' ' ')
if [ -z "$refs" ]; then
  if [ -s "$WORK/ref-urls.txt" ]; then
    refs="(the issue has pictures but they could not be downloaded; judge from the text)"
  else
    refs="(none attached)"
  fi
fi

git fetch -q --no-tags origin "+refs/heads/*:refs/remotes/origin/*"
branch=$(git branch -r --list "origin/claude/issue-$N-*" "origin/codex/issue-$N-*" | sed 's#^ *origin/##' | sort -t- -k3 | tail -1)

# What this issue's branch changed (empty when there is no branch yet).
mine=""
if [ -n "$branch" ]; then
  mine=$(git diff --name-only "origin/$STAGING_BRANCH...origin/$branch")
  git checkout -q --detach "origin/$branch"
  git lfs pull >/dev/null 2>&1 || true          # so changed pictures can be opened
  git diff --stat "origin/$STAGING_BRANCH...HEAD" > "$WORK/diff-stat.txt"
  git diff "origin/$STAGING_BRANCH...HEAD" -- . ':(exclude)*.png' ':(exclude)*.jpg' ':(exclude)*.psd' ':(exclude)*.psb' > "$WORK/diff.patch"
  work_note="This issue's latest branch is $branch. What it changed: $WORK/diff-stat.txt and $WORK/diff.patch (text changes vs test-dev); the files themselves are checked out, so open changed pictures directly."
else
  work_note="This issue has no branch yet: no work has been done, so judge the request itself."
fi

prompt_rules="Also write \`prompt\`: an improved version of the request for the Claude worker, in simple Thai (code, file and
object names in English), ready to send after @claude. Keep everything the teammate asked for, add what is
missing (scene, object, items, dialogue assets, what the player sees, what counts as done), fix what you
found above, name the existing files or components to reuse, and list the assumptions it makes. It replaces
nothing in the issue; the teammate decides whether to send it."

# Asks Fable for a JSON answer (prompt file $1, schema $2, output file $3). Falls back to Opus once.
judge_model=""
ask_judge() {
  for model in "$FABLE_MODEL" opus; do
    claude -p "$(cat "$1")" --model "$model" --allowedTools "Read,Glob,Grep,Task,Agent" --max-turns 40 \
      --output-format json --json-schema "$2" > "$WORK/judge-raw.json" 2> "$WORK/judge-err.txt" || true
    if jq -e '.structured_output | type == "object"' "$WORK/judge-raw.json" >/dev/null 2>&1; then
      jq -c '.structured_output' "$WORK/judge-raw.json" > "$3"
      judge_model="$model"
      return 0
    fi
    echo "::warning::$model gave no answer: $(jq -r '.result // empty' "$WORK/judge-raw.json" 2>/dev/null | head -c 300) $(head -c 300 "$WORK/judge-err.txt")"
  done
  return 1
}

judge_label() {
  if [ "$judge_model" = "$FABLE_MODEL" ]; then
    echo "Claude Fable 5.2"
  else
    echo "Claude Opus 5.5 (Fable ใช้ไม่ได้ในรอบนี้ อาจเพราะแพลนไม่มีโควตา Fable)"
  fi
}

# Posts the answer: the reply, then the improved prompt in a block that is easy to copy.
post_answer() {
  {
    printf '%s' "$1"
    jq -r '.reply' "$2"
    printf '\n\n<details><summary><b>Prompt ที่ Fable ปรับให้</b> (ถ้าจะใช้ พิมพ์คอมเมนต์ใหม่ว่า <code>@claude ทำตาม prompt ของ Fable ด้านบน</code> หรือคัดลอกไปแก้ก่อนก็ได้)</summary>\n\n````text\n'
    jq -r '.prompt' "$2"
    printf '\n````\n</details>\n\n<sub>ตรวจโดย %s (`-fable`) Fable อ่านอย่างเดียว ไม่ได้แก้ไฟล์</sub>\n' "$(judge_label)"
  } | say
}

common_read="- $WORK/thread.txt : the issue and every comment, oldest first. The latest comment with \"-fable\" is the command.
- Reference pictures: $refs
- CLAUDE.md and .claude/rules/team-requests.md. Search the project (Assets/) when you need to.
You may ask the read-only advisor agents in .claude/agents/ at most twice."

# ================================================================== 1. check for overlap
if [ "$mode" = "check" ]; then
  {
    echo "## This issue's branch: ${branch:-(none yet)}"
    printf '%s\n' "$mine"
    echo
    echo "## Other open issue branches (files changed since test-dev; SAME = also changed by this issue)"
    for b in $(git branch -r --list "origin/claude/issue-*" "origin/codex/issue-*" | sed 's#^ *origin/##'); do
      case "$b" in */issue-$N-*) continue ;; esac
      echo "### $b"
      git diff --name-only "origin/$STAGING_BRANCH...origin/$b" | while read -r f; do
        if [ -n "$mine" ] && printf '%s\n' "$mine" | grep -qxF "$f"; then echo "SAME $f"; else echo "     $f"; fi
      done
    done
    echo
    echo "## Files changed on dev that test-dev does not have yet"
    git diff --name-only "origin/$STAGING_BRANCH...origin/dev"
  } > "$WORK/overlap.txt" 2>&1

  cat > "$WORK/check-prompt.txt" <<EOF
You are Claude Fable, checking GitHub issue #$N of Project Juniparn (a Unity HD-2D puzzle game) for overlap.
You only read; you never edit.

Read:
$common_read
- $WORK/overlap.txt : files this issue's branch changed, files every other open issue branch changed (lines
  marked SAME touch the same file), and files changed on dev that test-dev lacks.
$work_note

Find what this request or its branch overlaps with:
1. Other issue branches or dev changing the same files, scenes or prefabs (a scene or prefab changed in two
   places is a merge conflict waiting to happen; give the issue numbers).
2. Something that already exists in the project and does the same job (point to the file and how to use it).
3. A locked rule or a CLAUDE.md hard stop the request runs into. $who_note
4. Anything else in the open work this would break or duplicate.

Write \`reply\` in simple, friendly Thai (code and file names in English): first one line saying whether
anything overlaps, then each finding with what to do about it. Short; no padding.
$prompt_rules
EOF
  schema='{"type":"object","properties":{"overlap":{"type":"boolean"},"reply":{"type":"string"},"prompt":{"type":"string"}},"required":["overlap","reply","prompt"]}'
  if ask_judge "$WORK/check-prompt.txt" "$schema" "$WORK/answer.json"; then
    post_answer "" "$WORK/answer.json"
    exit 0
  fi
  echo "เรียก Fable (และ Opus สำรอง) ไม่สำเร็จ ยังตรวจไม่ได้ครับ ลองสั่ง \`-fable\` ใหม่อีกครั้ง หรือแจ้ง @$OAK_LOGIN" | say
  exit 1
fi

# ================================================================== 2. score against the reference
cat > "$WORK/score-prompt.txt" <<EOF
You are Claude Fable, the reviewer for GitHub issue #$N of Project Juniparn (a Unity HD-2D puzzle game).
You check how well the work matches the reference and score it out of 10. You only read; you never edit.

Read:
$common_read
$work_note

Score 0-10. With a branch: how closely the result matches the reference pictures and the request (10 =
matches), counting whether it follows the project rules and would work in Unity; breaking a locked rule caps
it at 4. Without a branch: how ready the request is for a worker to build exactly what the reference shows.
Unity cannot run here, so judge from the files and give no credit for what you cannot see. Be strict and
consistent: the same work must get the same score if asked again. The requester's target is $target/10.
$who_note

Write \`reply\` in simple, friendly Thai (code and file names in English): what matches, what does not yet,
and what is still needed to reach $target/10. Short; no padding.
$prompt_rules When the score is below $target, the prompt is what the worker must change to reach it.
EOF
schema='{"type":"object","properties":{"score":{"type":"integer","minimum":0,"maximum":10},"reply":{"type":"string"},"prompt":{"type":"string"}},"required":["score","reply","prompt"]}'
if ! ask_judge "$WORK/score-prompt.txt" "$schema" "$WORK/answer.json"; then
  echo "เรียก Fable (และ Opus สำรอง) ไม่สำเร็จ ยังให้คะแนนไม่ได้ครับ ลองสั่ง \`-fable\` ใหม่อีกครั้ง หรือแจ้ง @$OAK_LOGIN" | say
  exit 1
fi
score=$(jq -r '.score' "$WORK/answer.json")
if [ -n "$branch" ]; then what="งานใน \`$branch\`"; else what="คำขอ (ยังไม่มีงาน)"; fi
if [ "$score" -ge "$target" ]; then
  head="**คะแนน $score/10** ($what) ถึงเป้า $target/10 แล้ว"
else
  head="**คะแนน $score/10** ($what) ยังไม่ถึงเป้า $target/10 ส่ง prompt ด้านล่างให้ @claude แก้ แล้วสั่ง \`-fable\` ตรวจใหม่ได้"
fi
post_answer "$head

" "$WORK/answer.json"
