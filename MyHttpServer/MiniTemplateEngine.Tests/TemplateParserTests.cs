using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniTemplateEngine.Internal;

namespace MiniTemplateEngine.Tests;

[TestClass]
public class TemplateParserTests
{
    private static List<Node> Parse(string template) =>
        new TemplateParser(Tokenizer.Tokenize(template)).Parse();

    [TestMethod]
    public void Parse_EmptyTokenList_ReturnsNoNodes()
    {
        Assert.AreEqual(0, new TemplateParser(new List<Token>()).Parse().Count);
    }

    [TestMethod]
    public void Parse_TextAndVariable_ReturnsTextAndVariableNodes()
    {
        var nodes = Parse("a${x}");

        Assert.AreEqual(2, nodes.Count);
        Assert.IsInstanceOfType(nodes[0], typeof(TextNode));
        Assert.IsInstanceOfType(nodes[1], typeof(VariableNode));
        Assert.AreEqual("x", ((VariableNode)nodes[1]).Expression);
    }

    [TestMethod]
    public void Parse_IfWithElse_FillsBothBranches()
    {
        var node = (IfNode)Parse("$if(a)T$elseE$endif").Single();

        Assert.AreEqual("a", node.Condition);
        Assert.AreEqual("T", ((TextNode)node.ThenBranch.Single()).Text);
        Assert.AreEqual("E", ((TextNode)node.ElseBranch.Single()).Text);
    }

    [TestMethod]
    public void Parse_IfWithoutElse_LeavesElseBranchEmpty()
    {
        var node = (IfNode)Parse("$if(a)T$endif").Single();

        Assert.AreEqual(1, node.ThenBranch.Count);
        Assert.AreEqual(0, node.ElseBranch.Count);
    }

    [TestMethod]
    public void Parse_Foreach_FillsVariableCollectionAndBody()
    {
        var node = (ForeachNode)Parse("$foreach(i in Items)${i}$endfor").Single();

        Assert.AreEqual("i", node.VariableName);
        Assert.AreEqual("Items", node.Collection);
        Assert.IsInstanceOfType(node.Body.Single(), typeof(VariableNode));
    }

    [TestMethod]
    public void Parse_IfInsideForeach_BuildsNestedTree()
    {
        var loop = (ForeachNode)Parse("$foreach(i in Items)$if(i)Y$endif$endfor").Single();

        Assert.IsInstanceOfType(loop.Body.Single(), typeof(IfNode));
    }

    [TestMethod]
    public void Parse_ForeachInsideElseBranch_BuildsNestedTree()
    {
        var node = (IfNode)Parse("$if(a)A$else$foreach(i in Items)${i}$endfor$endif").Single();

        Assert.IsInstanceOfType(node.ElseBranch.Single(), typeof(ForeachNode));
    }

    [TestMethod]
    public void Parse_NodesAfterConstruction_AreKeptInOrder()
    {
        var nodes = Parse("a$if(x)b$endifc");

        Assert.AreEqual(3, nodes.Count);
        Assert.IsInstanceOfType(nodes[0], typeof(TextNode));
        Assert.IsInstanceOfType(nodes[1], typeof(IfNode));
        Assert.IsInstanceOfType(nodes[2], typeof(TextNode));
    }

    [TestMethod]
    public void Parse_IfWithoutEndif_ThrowsFormatExceptionMentioningEndif()
    {
        var ex = Assert.ThrowsException<FormatException>(() => Parse("$if(a)T"));
        StringAssert.Contains(ex.Message, "$endif");
    }

    [TestMethod]
    public void Parse_ForeachWithoutEndfor_ThrowsFormatExceptionMentioningEndfor()
    {
        var ex = Assert.ThrowsException<FormatException>(() => Parse("$foreach(i in Items)x"));
        StringAssert.Contains(ex.Message, "$endfor");
    }

    [TestMethod]
    public void Parse_TopLevelEndif_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Parse("x$endif"));
    }

    [TestMethod]
    public void Parse_TopLevelEndfor_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Parse("x$endfor"));
    }

    [TestMethod]
    public void Parse_TopLevelElse_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Parse("$else"));
    }

    [TestMethod]
    public void Parse_ElseInsideForeachWithoutIf_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Parse("$foreach(i in Items)$else$endfor"));
    }

    [TestMethod]
    public void Parse_MismatchedClosing_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Parse("$if(a)$foreach(i in Items)$endif$endfor"));
    }
}
