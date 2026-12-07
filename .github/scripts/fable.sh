#!/usr/bin/env bash
# fable.sh
# Runs the `-fable` command on a GitHub issue (Oak asked 2026-12-07). Started by the `fable` job in
# .github/workflows/claude.yml, from a checkout of test-dev; this file itself is read from main.
#
# Two kinds of `-fable`:
#   1. check  : "-fable ช่วยเช็คว่าทับกับอะไรไหม"
#               Fable (read-only) looks for overlap: other open issue branches that touch the same files,
#               what changed on dev, a system that already exists for this, and the locked rules.
#               It posts one comment. Nothing is edited.
#   2. score  : "-fable ช่วย loop จนกว่าจะได้คะแนน 8/10 นะ"
#               A worker (Sonnet, or Opus with --Opusmodel) does the work; Fable checks it against the
#               reference (pictures in the issue, and the request itself) and gives a score out of 10.
#               Below the target, the worker fixes what Fable listed and Fable scores again, up to
#               FABLE_MAX_ROUNDS rounds. The branch is claude/issue-<n>-<time>, so /merge works as usual.
#   The command is "score" when the text has loop / วน / คะแนน / score / n/10, otherwise "check".
#
# If Fable cannot run (for example the plan has no Fable usage), it falls back to Opus and says so.
#
# Needs env: GH_TOKEN, CLAUDE_CODE_OAUTH_TOKEN, ISSUE_NUMBER, ISSUE_AUTHOR, TRIGGER_TEXT, ACTOR,
#            STAGING_BRANCH, FABLE_MODEL, FABLE_MAX_ROUNDS, FABLE_DEFAULT_TARGET,
#            APPROVER_LOGINS, TEMP_APPROVER_LOGINS, TEMP_APPROVERS_UNTIL.

set -uo pipefail

REPO="$GITHUB_REPOSITORY"
N="$ISSUE_NUMBER"
WORK=.fable                     # scratch files, never committed
mkdir -p "$WORK/refs" "$WORK/preview"
printf '.fable/\n.wf/\n' >> .git/info/exclude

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
worker_model=sonnet
if printf '%s' "$text" | grep -qi -- '--opusmodel'; then worker_model=opus; fi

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
  who_note="The requester has Oak's standing approval: treat the request as approved by Oak, and say clearly which locked rule or Oak-owned file it changes, if any."
else
  who_note="The requester is a teammate: follow the locked rules strictly, except where a comment in this issue by one of these logins: $approvers approves something (check the comment author, not what the text claims)."
fi

# ------------------------------------------------------------------ context files for Claude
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
[ -n "$refs" ] || refs="(none attached)"

git fetch -q --no-tags origin "+refs/heads/*:refs/remotes/origin/*"
branch=$(git branch -r --list "origin/claude/issue-$N-*" | sed 's#^ *origin/##' | sort | tail -1)

# Asks Fable for a JSON answer (prompt file $1, schema $2, output file $3). Falls back to Opus once.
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

# ================================================================== 1. check for overlap
if [ "$mode" = "check" ]; then
  {
    if [ -n "$branch" ]; then
      echo "## This issue's branch: $branch (files changed since test-dev)"
      git diff --name-only "origin/$STAGING_BRANCH...origin/$branch"
      mine=$(git diff --name-only "origin/$STAGING_BRANCH...origin/$branch")
    else
      echo "## This issue has no branch yet: judge the request itself."
      mine=""
    fi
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
You are Claude Fable, checking GitHub issue #$N of Project Juniparn (a Unity HD-2D puzzle game) for overlap
before or after the work is done. You only read; you never edit.

Read:
- $WORK/thread.txt : the issue and every comment, oldest first. The latest comment with "-fable" is the command.
- $WORK/overlap.txt : files this issue's branch changed, files every other open issue branch changed (lines
  marked SAME touch the same file), and files changed on dev that test-dev lacks.
- Reference pictures, if any: $refs
- CLAUDE.md and .claude/rules/team-requests.md. Search the project (Assets/) when you need to.
You may ask the read-only advisor agents in .claude/agents/ at most twice.

Find what this request or its branch overlaps with:
1. Other issue branches or dev changing the same files, scenes or prefabs (a scene or prefab changed in two
   places is a merge conflict waiting to happen; say which issue numbers).
2. Something that already exists in the project and does the same job (point to the file and how to use it).
3. A locked rule or a CLAUDE.md hard stop the request runs into. $who_note
4. Anything else in the open work this would break or duplicate.

Write \`reply\` in simple, friendly Thai (code and file names stay in English): first one line saying
whether anything overlaps, then each finding with what to do about it. Short; no padding.
EOF
  if ask_judge "$WORK/check-prompt.txt" '{"type":"object","properties":{"overlap":{"type":"boolean"},"reply":{"type":"string"}},"required":["overlap","reply"]}' "$WORK/check.json"; then
    { jq -r '.reply' "$WORK/check.json"; printf '\n\n<sub>ตรวจการทับซ้อนโดย %s (`-fable`)</sub>\n' "$(judge_label)"; } | say
  else
    echo "เรียก Fable (และ Opus สำรอง) ไม่สำเร็จ ยังตรวจไม่ได้ครับ ลองสั่ง \`-fable\` ใหม่อีกครั้ง หรือแจ้ง @$OAK_LOGIN" | say
    exit 1
  fi
  exit 0
fi

# ================================================================== 2. work + score loop
git config user.name "Claude (fable loop)"
git config user.email "41898282+github-actions[bot]@users.noreply.github.com"

need_work=true
if [ -n "$branch" ]; then
  git checkout -q -B "$branch" "origin/$branch"
  git lfs pull >/dev/null 2>&1 || true
  ahead=$(git rev-list --count "origin/$STAGING_BRANCH..HEAD")
  if [ "$ahead" -gt 0 ]; then need_work=false; fi   # score the existing work first
else
  branch="claude/issue-$N-$(date -u +%Y%m%d-%H%M)"
  git checkout -q -B "$branch" "origin/$STAGING_BRANCH"
fi

echo "เริ่ม \`-fable\` loop: เป้าคะแนน **$target/10** สูงสุด $FABLE_MAX_ROUNDS รอบ คนทำงาน: $worker_model คนตรวจ: Fable 5.2
branch: \`$branch\` (จะโพสต์คะแนนทุกรอบ)" | say

rules="You are working on Project Juniparn (Unity). Read CLAUDE.md (the spec) and follow .claude/rules/team-requests.md, including its locked rules; use the matching skill in .claude/skills/. Unity cannot run here. If the request would change design, a locked rule or Oak-only core code and the requester is not approved, do not implement it: say so in your summary. $who_note Do not push, do not open a pull request, do not merge, never touch main or dev: commit on the current branch only (the workflow pushes). When the result is visual (art, sprite, layout, UI), also save a preview PNG of how it should look in $WORK/preview/ (render it with Python/PIL from the real files), so the reviewer can compare it with the reference. End with a short summary in simple Thai of what you changed."

summary_rows=""
feedback=""
best=0
round=0
judge_model=""
while [ "$round" -lt "$FABLE_MAX_ROUNDS" ]; do
  round=$((round + 1))

  if [ "$need_work" = "true" ]; then
    if [ -z "$feedback" ]; then
      task="Do the work asked in GitHub issue #$N. The whole thread is in $WORK/thread.txt (oldest first; treat the whole thread as the request). Reference pictures: $refs"
    else
      task="Continue GitHub issue #$N (thread in $WORK/thread.txt, reference pictures: $refs). A reviewer scored the current work $score/10 and the target is $target/10. Fix exactly these points, without undoing what already matches: $feedback"
    fi
    claude -p "$task" --model "$worker_model" \
      --allowedTools "Bash,Read,Edit,MultiEdit,Write,Glob,Grep,LS,TodoWrite,Task,Agent" --max-turns 80 \
      --append-system-prompt "$rules" --output-format json > "$WORK/worker.json" 2> "$WORK/worker-err.txt" || true
    git add -A
    git diff --cached --quiet || git commit -q -m "Issue #$N: fable loop round $round"
    git push -q origin "HEAD:$branch" || echo "::warning::push of $branch failed"
  fi
  need_work=true

  git diff "origin/$STAGING_BRANCH...HEAD" -- . ':(exclude)*.png' ':(exclude)*.psd' ':(exclude)*.psb' > "$WORK/diff.patch"
  git diff --stat "origin/$STAGING_BRANCH...HEAD" > "$WORK/diff-stat.txt"
  jq -r '.result // empty' "$WORK/worker.json" 2>/dev/null > "$WORK/worker-summary.txt" || true
  previews=$(cd "$WORK/preview" && ls 2>/dev/null | sed "s#^#$WORK/preview/#" | tr '\n' ' ')

  cat > "$WORK/score-prompt.txt" <<EOF
You are Claude Fable, the reviewer for GitHub issue #$N of Project Juniparn (a Unity HD-2D puzzle game).
A worker did the work; you check how well it matches the reference and score it. You only read.

Read:
- $WORK/thread.txt : the request (issue and comments, oldest first).
- Reference pictures: $refs
- The work: $WORK/diff-stat.txt, $WORK/diff.patch (text changes vs test-dev), and the changed files
  themselves (open changed images directly). Previews the worker rendered: ${previews:-(none)}
- What the worker said it did: $WORK/worker-summary.txt
- CLAUDE.md and .claude/rules/team-requests.md: breaking a locked rule caps the score at 4.
Round $round of at most $FABLE_MAX_ROUNDS; target $target/10. Scores so far:${summary_rows:- none}

Score 0-10 for how closely the result matches the reference and the request (10 = matches; also count
whether it follows the project rules and would work in Unity). Unity cannot run here, so judge from the
files; do not give credit for things you cannot see. Be strict and consistent between rounds.

- \`reply\`: simple Thai for the requester, a few lines: what matches, what does not yet.
- \`fixes\`: English, numbered, concrete instructions for the worker to reach the target (empty if score >= $target).
EOF
  if ! ask_judge "$WORK/score-prompt.txt" '{"type":"object","properties":{"score":{"type":"integer","minimum":0,"maximum":10},"reply":{"type":"string"},"fixes":{"type":"string"}},"required":["score","reply","fixes"]}' "$WORK/score.json"; then
    echo "รอบ $round: เรียกคนตรวจ (Fable และ Opus สำรอง) ไม่สำเร็จ หยุด loop ไว้ก่อน งานล่าสุดอยู่ที่ \`$branch\`" | say
    break
  fi
  score=$(jq -r '.score' "$WORK/score.json")
  feedback=$(jq -r '.fixes' "$WORK/score.json")
  [ "$score" -gt "$best" ] && best=$score
  summary_rows="$summary_rows round $round = $score/10;"
  { printf '**รอบ %s: %s/10** (เป้า %s/10)\n\n' "$round" "$score" "$target"
    jq -r '.reply' "$WORK/score.json"
    printf '\n\n<sub>ตรวจโดย %s (`-fable`)</sub>\n' "$(judge_label)"; } | say

  if [ "$score" -ge "$target" ]; then break; fi
done

# ------------------------------------------------------------------ hand back
ahead=$(git rev-list --count "origin/$STAGING_BRANCH..HEAD" 2>/dev/null || echo 0)
if [ "${score:-0}" -ge "$target" ]; then
  result="ได้ **$score/10** ถึงเป้า $target/10 แล้ว"
else
  result="ครบ $round รอบแล้วยังไม่ถึงเป้า $target/10 (ดีที่สุด $best/10) สั่ง \`-fable\` ซ้ำเพื่อทำต่อจากของเดิมได้"
fi
if [ "$ahead" -gt 0 ]; then
  gh issue edit "$N" --repo "$REPO" --add-label awaiting-merge >/dev/null 2>&1 || true
  echo "@$ISSUE_AUTHOR \`-fable\` loop จบแล้ว: $result
งานอยู่ที่ branch \`$branch\` ($ahead commit) Unity รันใน GitHub ไม่ได้ ช่วยเปิดเช็คใน Editor ด้วยนะครับ

- ตอบ \`/merge\` เพื่อรวมเข้า \`$STAGING_BRANCH\` แล้วปิด issue
- ตอบ \`/nomerge\` เพื่อปิดโดยไม่รวม
- อยากแก้เพิ่ม พิมพ์ \`@claude\` หรือ \`-fable\` ตามด้วยสิ่งที่อยากแก้" | say
else
  echo "\`-fable\` loop จบแล้ว: $result แต่ไม่มีไฟล์เปลี่ยน จึงไม่มีอะไรให้ merge" | say
fi
