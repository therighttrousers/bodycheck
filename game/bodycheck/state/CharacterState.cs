using Godot;

namespace BodyCheck.State;

/// <summary>
/// A speaker in the story, named by its kind. Every entity is a character, and so is the
/// <see cref="GameState.Voice"/>, which isn't an entity, so that every speaker's name is translated the same way. The
/// story and dialogue read this object. Its <see cref="Name"/> is translated in <see cref="GameState.KindContext"/>.
/// Subclasses may give a different name.
/// </summary>
public partial class CharacterState(string kindName) : RefCounted
{
    /// <summary>
    /// The untranslated name of this character's kind. Only some kinds' names are marked with
    /// <see cref="Translatable.Mark"/>. A speaker's avatar is named for it, so a door's avatar is <c>Door.png</c>.
    /// </summary>
    public string KindName => kindName;

    /// <summary>
    /// The name to show for this character, translated into the current locale each time it is read, so callers
    /// shouldn't keep it. A plain character's name is its translated kind name. Dialogue lines name a speaker by this
    /// name, and <see cref="GameState.GetSpeaker"/> matches it.
    /// </summary>
    public virtual string Name => Translatable.Translate(KindName, GameState.KindContext);

    /// <summary>The name before translation. For a plain character, this is its kind's name.</summary>
    public virtual string UntranslatedName => KindName;
}
