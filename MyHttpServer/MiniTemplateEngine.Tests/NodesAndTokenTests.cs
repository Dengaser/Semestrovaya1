using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniTemplateEngine.Internal;

namespace MiniTemplateEngine.Tests;

[TestClass]
public class NodesAndTokenTests
{
    [TestMethod]
    public void Token_Constructor_StoresAllValues()
    {
        var token = new Token(TokenType.Foreach, "Items", "item");

        Assert.AreEqual(TokenType.Foreach, token.Type);
        Assert.AreEqual("Items", token.Value);
        Assert.AreEqual("item", token.Extra);
    }

    [TestMethod]
    public void Token_Constructor_DefaultsToEmptyStrings()
    {
        var token = new Token(TokenType.Else);

        Assert.AreEqual("", token.Value);
        Assert.AreEqual("", token.Extra);
    }

    [TestMethod]
    public void TextNode_StoresText()
    {
        Assert.AreEqual("hi", new TextNode("hi").Text);
    }

    [TestMethod]
    public void VariableNode_StoresExpression()
    {
        Assert.AreEqual("user.Name", new VariableNode("user.Name").Expression);
    }

    [TestMethod]
    public void IfNode_StoresConditionAndStartsWithEmptyBranches()
    {
        var node = new IfNode("a > 1");

        Assert.AreEqual("a > 1", node.Condition);
        Assert.AreEqual(0, node.ThenBranch.Count);
        Assert.AreEqual(0, node.ElseBranch.Count);
    }

    [TestMethod]
    public void ForeachNode_StoresVariableCollectionAndStartsWithEmptyBody()
    {
        var node = new ForeachNode("item", "Items");

        Assert.AreEqual("item", node.VariableName);
        Assert.AreEqual("Items", node.Collection);
        Assert.AreEqual(0, node.Body.Count);
    }
}
