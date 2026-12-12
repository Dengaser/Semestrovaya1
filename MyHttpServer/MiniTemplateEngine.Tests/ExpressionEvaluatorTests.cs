using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniTemplateEngine.Internal;

namespace MiniTemplateEngine.Tests;

[TestClass]
public class ExpressionEvaluatorTests
{
    private static Dictionary<string, object?> NewScope() => new(StringComparer.OrdinalIgnoreCase);

    private static bool Eval(string condition, Dictionary<string, object?>? scope = null) =>
        ExpressionEvaluator.EvaluateCondition(condition, new ExprModel(), scope ?? NewScope());

    // ---------- Resolve ----------

    [TestMethod]
    public void Resolve_ModelMember_ReturnsValue()
    {
        Assert.AreEqual("abc", ExpressionEvaluator.Resolve("Text", new ExprModel(), NewScope()));
    }

    [TestMethod]
    public void Resolve_ModelAlias_IsSkipped()
    {
        Assert.AreEqual("abc", ExpressionEvaluator.Resolve("model.Text", new ExprModel(), NewScope()));
    }

    [TestMethod]
    public void Resolve_NestedPath_ReturnsInnerValue()
    {
        Assert.AreEqual("Bob", ExpressionEvaluator.Resolve("Owner.Name", new ExprModel(), NewScope()));
    }

    [TestMethod]
    public void Resolve_ScopeVariable_HasPriorityOverModel()
    {
        var scope = NewScope();
        scope["Text"] = "fromScope";

        Assert.AreEqual("fromScope", ExpressionEvaluator.Resolve("Text", new ExprModel(), scope));
    }

    [TestMethod]
    public void Resolve_ScopeVariableWithPath_ReadsMemberOfVariable()
    {
        var scope = NewScope();
        scope["o"] = new Owner { Name = "Alice" };

        Assert.AreEqual("Alice", ExpressionEvaluator.Resolve("o.Name", new ExprModel(), scope));
    }

    [TestMethod]
    public void Resolve_ScopeLookup_IsCaseInsensitive()
    {
        var scope = NewScope();
        scope["Item"] = 5;

        Assert.AreEqual(5, ExpressionEvaluator.Resolve("item", new ExprModel(), scope));
    }

    [TestMethod]
    public void Resolve_NullInTheMiddleOfPath_ReturnsNull()
    {
        Assert.IsNull(ExpressionEvaluator.Resolve("Nothing.Length", new ExprModel(), NewScope()));
    }

    [TestMethod]
    public void Resolve_MissingMember_ReturnsNull()
    {
        Assert.IsNull(ExpressionEvaluator.Resolve("Missing", new ExprModel(), NewScope()));
        Assert.IsNull(ExpressionEvaluator.Resolve("Owner.Missing", new ExprModel(), NewScope()));
    }

    [TestMethod]
    public void Resolve_EmptyPath_ReturnsNull()
    {
        Assert.IsNull(ExpressionEvaluator.Resolve("", new ExprModel(), NewScope()));
    }

    // ---------- TryGetMember ----------

    [TestMethod]
    public void TryGetMember_PublicProperty_ReturnsTrueAndValue()
    {
        bool found = ExpressionEvaluator.TryGetMember(new ExprModel(), "Number", out var value);

        Assert.IsTrue(found);
        Assert.AreEqual(10, value);
    }

    [TestMethod]
    public void TryGetMember_IgnoresCase()
    {
        Assert.IsTrue(ExpressionEvaluator.TryGetMember(new ExprModel(), "TEXT", out var value));
        Assert.AreEqual("abc", value);
    }

    [TestMethod]
    public void TryGetMember_PrivateProperty_IsReadable()
    {
        Assert.IsTrue(ExpressionEvaluator.TryGetMember(new ExprModel(), "Hidden", out var value));
        Assert.AreEqual("h", value);
    }

    [TestMethod]
    public void TryGetMember_PublicField_IsReadable()
    {
        Assert.IsTrue(ExpressionEvaluator.TryGetMember(new ExprModel(), "PublicField", out var value));
        Assert.AreEqual(7, value);
    }

    [TestMethod]
    public void TryGetMember_Missing_ReturnsFalseAndNull()
    {
        bool found = ExpressionEvaluator.TryGetMember(new ExprModel(), "Nope", out var value);

        Assert.IsFalse(found);
        Assert.IsNull(value);
    }

    // ---------- EvaluateCondition: истинность ----------

    [TestMethod]
    public void EvaluateCondition_Truthiness()
    {
        Assert.IsTrue(Eval("Flag"));
        Assert.IsTrue(Eval("Text"));
        Assert.IsTrue(Eval("Items"));
        Assert.IsTrue(Eval("Number"));
        Assert.IsTrue(Eval("Obj"));
        Assert.IsTrue(Eval("true"));

        Assert.IsFalse(Eval("Empty"));
        Assert.IsFalse(Eval("Nothing"));
        Assert.IsFalse(Eval("NoItems"));
        Assert.IsFalse(Eval("Zero"));
        Assert.IsFalse(Eval("Missing"));
        Assert.IsFalse(Eval("false"));
        Assert.IsFalse(Eval("null"));
    }

    [TestMethod]
    public void EvaluateCondition_Negation()
    {
        Assert.IsFalse(Eval("!Flag"));
        Assert.IsTrue(Eval("!Empty"));
        Assert.IsFalse(Eval("! Flag"));
    }

    // ---------- EvaluateCondition: числа ----------

    [TestMethod]
    public void EvaluateCondition_NumericOperators()
    {
        Assert.IsTrue(Eval("Number == 10"));
        Assert.IsFalse(Eval("Number != 10"));
        Assert.IsTrue(Eval("Number > 5"));
        Assert.IsFalse(Eval("Number < 5"));
        Assert.IsTrue(Eval("Number >= 10"));
        Assert.IsFalse(Eval("Number <= 9"));
    }

    [TestMethod]
    public void EvaluateCondition_DoubleAndDecimal_AreComparedAsNumbers()
    {
        Assert.IsTrue(Eval("Ratio > 2.4"));
        Assert.IsTrue(Eval("Money == 3.5"));
        Assert.IsTrue(Eval("Number == 10.0"));
    }

    // ---------- EvaluateCondition: строки, null, bool ----------

    [TestMethod]
    public void EvaluateCondition_StringOperators()
    {
        Assert.IsTrue(Eval("Text == 'abc'"));
        Assert.IsTrue(Eval("Text == \"abc\""));
        Assert.IsTrue(Eval("Text == 'ABC'"));
        Assert.IsTrue(Eval("Text != 'x'"));
        Assert.IsTrue(Eval("Text > 'abb'"));
        Assert.IsTrue(Eval("Text < 'abd'"));
        Assert.IsTrue(Eval("Text >= 'abc'"));
        Assert.IsTrue(Eval("Text <= 'abc'"));
    }

    [TestMethod]
    public void EvaluateCondition_NullComparison()
    {
        Assert.IsTrue(Eval("Nothing == null"));
        Assert.IsFalse(Eval("Nothing != null"));
        Assert.IsTrue(Eval("Text != null"));
        Assert.IsFalse(Eval("Empty == null"));
    }

    [TestMethod]
    public void EvaluateCondition_BooleanComparison()
    {
        Assert.IsTrue(Eval("Flag == true"));
        Assert.IsFalse(Eval("Flag == false"));
    }

    [TestMethod]
    public void EvaluateCondition_StringVersusNumber_IsComparedAsText()
    {
        Assert.IsFalse(Eval("Text == 10"));
    }

    [TestMethod]
    public void EvaluateCondition_ExtraWhitespace_IsIgnored()
    {
        Assert.IsTrue(Eval("   Number   ==   10   "));
    }

    [TestMethod]
    public void EvaluateCondition_UsesScopeVariables()
    {
        var scope = NewScope();
        scope["x"] = 5;

        Assert.IsTrue(Eval("x > 3", scope));
        Assert.IsFalse(Eval("x > 30", scope));
    }
}
