using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniTemplateEngine.Internal;

namespace MiniTemplateEngine.Tests;

[TestClass]
public class TokenizerTests
{
    [TestMethod]
    public void Tokenize_EmptyString_ReturnsNoTokens()
    {
        Assert.AreEqual(0, Tokenizer.Tokenize("").Count);
    }

    [TestMethod]
    public void Tokenize_PlainText_ReturnsSingleTextToken()
    {
        var tokens = Tokenizer.Tokenize("<p>hello</p>");

        Assert.AreEqual(1, tokens.Count);
        Assert.AreEqual(TokenType.Text, tokens[0].Type);
        Assert.AreEqual("<p>hello</p>", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_Variable_SplitsTextAroundIt()
    {
        var tokens = Tokenizer.Tokenize("a${x}b");

        Assert.AreEqual(3, tokens.Count);
        Assert.AreEqual(TokenType.Text, tokens[0].Type);
        Assert.AreEqual("a", tokens[0].Value);
        Assert.AreEqual(TokenType.Variable, tokens[1].Type);
        Assert.AreEqual("x", tokens[1].Value);
        Assert.AreEqual(TokenType.Text, tokens[2].Type);
        Assert.AreEqual("b", tokens[2].Value);
    }

    [TestMethod]
    public void Tokenize_Variable_TrimsSpaces()
    {
        var tokens = Tokenizer.Tokenize("${  user.Name  }");

        Assert.AreEqual(1, tokens.Count);
        Assert.AreEqual("user.Name", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_If_StoresTrimmedCondition()
    {
        var tokens = Tokenizer.Tokenize("$if( a > 1 )");

        Assert.AreEqual(1, tokens.Count);
        Assert.AreEqual(TokenType.If, tokens[0].Type);
        Assert.AreEqual("a > 1", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_Foreach_StoresVariableAndCollection()
    {
        var tokens = Tokenizer.Tokenize("$foreach(item in model.Items)");

        Assert.AreEqual(1, tokens.Count);
        Assert.AreEqual(TokenType.Foreach, tokens[0].Type);
        Assert.AreEqual("item", tokens[0].Extra);
        Assert.AreEqual("model.Items", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_ElseEndifEndfor_ReturnTokensWithoutData()
    {
        var tokens = Tokenizer.Tokenize("$else$endif$endfor");

        Assert.AreEqual(3, tokens.Count);
        Assert.AreEqual(TokenType.Else, tokens[0].Type);
        Assert.AreEqual(TokenType.EndIf, tokens[1].Type);
        Assert.AreEqual(TokenType.EndFor, tokens[2].Type);
        Assert.AreEqual("", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_AdjacentConstructions_DoNotProduceEmptyTextTokens()
    {
        var tokens = Tokenizer.Tokenize("${a}${b}");

        Assert.AreEqual(2, tokens.Count);
        Assert.IsTrue(tokens.All(t => t.Type == TokenType.Variable));
    }

    [TestMethod]
    public void Tokenize_UnknownDollarSequence_StaysText()
    {
        var tokens = Tokenizer.Tokenize("price $5 and $foo");

        Assert.AreEqual(1, tokens.Count);
        Assert.AreEqual(TokenType.Text, tokens[0].Type);
        Assert.AreEqual("price $5 and $foo", tokens[0].Value);
    }

    [TestMethod]
    public void Tokenize_FullTemplate_KeepsOrder()
    {
        var tokens = Tokenizer.Tokenize("$if(a)X$elseY$endif");
        var types = tokens.Select(t => t.Type).ToArray();

        CollectionAssert.AreEqual(
            new[] { TokenType.If, TokenType.Text, TokenType.Else, TokenType.Text, TokenType.EndIf },
            types);
    }

    [TestMethod]
    public void Tokenize_MultilineText_IsKeptIntact()
    {
        var tokens = Tokenizer.Tokenize("line1\nline2${x}");

        Assert.AreEqual("line1\nline2", tokens[0].Value);
    }
}
