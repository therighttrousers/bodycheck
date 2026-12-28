using System;

using BodyCheck.Dialogue;

using GdUnit4;

using static GdUnit4.Assertions;

namespace BodyCheck.Tests;

[TestSuite]
public class DialogueTagsTest
{
    [TestCase]
    public void Reads_a_tag_by_its_whole_name_and_rejects_one_that_is_written_wrongly()
    {
        string[] tags = ["voice=a=b", "flag", "twice", "twice=1"];

        AssertThat(DialogueTags.ValueOf(tags, "voice")).IsEqual("a=b");
        AssertThat(DialogueTags.ValueOf(tags, "flag")).IsEqual("");
        AssertThat(DialogueTags.ValueOf(tags, "fla")).IsNull();
        AssertThat(DialogueTags.Has(tags, "flag")).IsTrue();
        AssertThat(DialogueTags.Has(tags, "fla")).IsFalse();
        AssertThrown(() => DialogueTags.Has(tags, "voice")).IsInstanceOf<FormatException>();
        AssertThrown(() => DialogueTags.ValueOf(tags, "twice")).IsInstanceOf<FormatException>();
    }
}
