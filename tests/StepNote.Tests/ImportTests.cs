using Xunit;

namespace StepNote.Tests;

public sealed class ImportTests
{
    [Fact]
    public void Parse_preserves_hierarchy_and_fenced_code()
    {
        var parts = Import.Parse("## 第一步：打开\n  1. 子列表\n~~~\n2. code\n~~~\n2. 确认\n步骤三：完成");

        Assert.Equal(4, parts.Count(x => x.Step));
        Assert.Equal("code", parts[2].Kind);
        Assert.Single(parts, x => x.ChildStep);
        Assert.Equal(3, parts.Count(x => x.TopStep));
    }

    [Fact]
    public void Auto_turns_numbered_instructions_into_steps()
    {
        var parts = Import.Auto("1. 打开销售明细表\n   确认日期和金额列。\n2. 筛选本月数据\n3. 导出工作簿");

        Assert.Equal(3, parts.Count(x => x.Step));
    }

    [Fact]
    public void Html_import_splits_nested_lists_into_steps()
    {
        var parts = Import.Html("<ol><li>打开<ul><li>提示</li></ul></li><li>保存</li></ol>", _ => new Part());

        Assert.Equal(3, parts.Count(x => x.Step));
        Assert.Equal(2, parts.Count(x => x.TopStep));
        Assert.Single(parts, x => x.ChildStep);
        Assert.Equal("提示", parts.Single(x => x.ChildStep).Text);
    }

    [Fact]
    public void RestoreFences_wraps_bare_language_blocks()
    {
        var text = Import.RestoreFences("bash\necho hello\nls -la");

        Assert.Contains("~~~bash", text);
        Assert.EndsWith("~~~", text.TrimEnd());
    }

    [Theory]
    [InlineData("bash", true)]
    [InlineData("sh", true)]
    [InlineData("Python", false)]
    [InlineData("not-a-language", false)]
    public void IsShell_only_matches_shell_languages(string language, bool expected)
    {
        Assert.Equal(expected, Import.IsShell(language));
    }

    [Theory]
    [InlineData("python", "python")]
    [InlineData(" not-a-language ", "")]
    public void Lang_normalizes_known_language_labels(string input, string expected)
    {
        Assert.Equal(expected, Import.Lang(input));
    }
}
