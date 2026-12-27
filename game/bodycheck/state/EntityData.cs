using System.Text.Json.Serialization;

namespace BodyCheck.State;

/// <summary>
/// The data that an entity saves. Each subtype is written to the save file with a <c>Kind</c> property that names it.
/// A subtype contains all of its kind's state, besides the ID and name, so that what is saved and what the game sees
/// can't drift apart. Put a kind's record in its state's file, before the state. Follow the rules in
/// <see cref="SaveData"/>'s remarks for each property, so that older saves still load.
/// </summary>
// Each subtype needs its own JsonDerivedType attribute, or the save file can't contain it. The string given to each
// attribute, such as "Door", is the Kind value in the save file, so renaming it breaks existing saves.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "Kind")]
[JsonDerivedType(typeof(PlayerData), "Player")]
[JsonDerivedType(typeof(DoorData), "Door")]
[JsonDerivedType(typeof(SwitchData), "Switch")]
[JsonDerivedType(typeof(ScriptData), "Script")]
public abstract record EntityData;
