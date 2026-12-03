// CharacterData
// One character who can speak in a Full dialogue: an id, a name and a portrait.
// Make one asset per character (the player, the grandma, every NPC). Change the
// portrait here once and every line that character speaks follows.
//
// Create with:
//   Right-click in Project > Create > Game > Dialogue > Character
//
// Put this on: nothing. It is a data asset.
// Assign in Inspector: Id, Display Name, Portrait, and tick Is Player for the player.

using UnityEngine;

[CreateAssetMenu(fileName = "Character", menuName = "Game/Dialogue/Character")]
public class CharacterData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("A unique short id, for example 'player' or 'grandma'. The JSON importer finds the character by this id. Never change it once dialogue uses it.")]
    [SerializeField] private string id;

    [Tooltip("The name shown on the text box, in every language.")]
    [SerializeField] private LocalizedString displayName;

    [Header("Look")]
    [Tooltip("The picture shown beside the text box while this character is in the conversation.")]
    [SerializeField] private Sprite portrait;

    [Header("Side")]
    [Tooltip("Tick for the player. The player is always on the left. Everyone else is on the right.")]
    [SerializeField] private bool isPlayer;

    // The unique id of this character.
    public string Id => id;

    // The name shown on the text box.
    public LocalizedString DisplayName => displayName;

    // The portrait picture.
    public Sprite Portrait => portrait;

    // True for the player, who is always shown on the left.
    public bool IsPlayer => isPlayer;
}
