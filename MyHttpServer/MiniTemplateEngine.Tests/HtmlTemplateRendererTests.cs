using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MiniTemplateEngine.Tests;

[TestClass]
public class HtmlTemplateRendererTests
{
    private readonly IHtmlTemplateRenderer _renderer = new HtmlTemplateRenderer();

    private static Library MakeLibrary(params (string Name, int Year)[] books) => new()
    {
        Title = "Lib",
        Books = books.Select(b => new TestBook { Name = b.Name, Year = b.Year }).ToList()
    };

    // ---------- Подстановка значений ----------

    [TestMethod]
    public void Variable_WithModelAlias_IsSubstituted()
    {
        var result = _renderer.RenderFromString("Hello, ${user.Name}!", new Person { Name = "Ваня" });
        Assert.AreEqual("Hello, Ваня!", result);
    }

    [TestMethod]
    public void Variable_WithoutAlias_IsSubstituted()
    {
        var result = _renderer.RenderFromString("${Name}", new Person { Name = "Ваня" });
        Assert.AreEqual("Ваня", result);
    }

    [TestMethod]
    public void Variable_IsCaseInsensitive()
    {
        var result = _renderer.RenderFromString("${user.name}", new Person { Name = "Ваня" });
        Assert.AreEqual("Ваня", result);
    }

    [TestMethod]
    public void Variable_WithSpacesInsideBraces_IsTrimmed()
    {
        var result = _renderer.RenderFromString("${ user.Name }", new Person { Name = "Ваня" });
        Assert.AreEqual("Ваня", result);
    }

    [TestMethod]
    public void Variable_Missing_RendersEmptyString()
    {
        var result = _renderer.RenderFromString("[${user.Missing}]", new Person());
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void Variable_Null_RendersEmptyString()
    {
        var result = _renderer.RenderFromString("[${user.Nick}]", new Person { Nick = null });
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void Variable_HtmlIsEncoded()
    {
        var result = _renderer.RenderFromString("${user.Name}", new Person { Name = "<b>&" });
        Assert.AreEqual("&lt;b&gt;&amp;", result);
    }

    [TestMethod]
    public void Variable_Double_UsesInvariantCulture()
    {
        var result = _renderer.RenderFromString("${user.Balance}", new Person { Balance = 1.5 });
        Assert.AreEqual("1.5", result);
    }

    [TestMethod]
    public void Variable_PrivateProperty_IsReadViaReflection()
    {
        var result = _renderer.RenderFromString("${Secret}", new SecretHolder());
        Assert.AreEqual("hidden", result);
    }

    [TestMethod]
    public void Variable_PrivateField_IsReadViaReflection()
    {
        var result = _renderer.RenderFromString("${_field}", new SecretHolder());
        Assert.AreEqual("fieldValue", result);
    }

    [TestMethod]
    public void Template_WithoutConstructions_IsReturnedAsIs()
    {
        var result = _renderer.RenderFromString("<p>Hi</p>", new Person());
        Assert.AreEqual("<p>Hi</p>", result);
    }

    // ---------- $if / $else ----------

    [TestMethod]
    public void If_ConditionTrue_RendersThenBranch()
    {
        var result = _renderer.RenderFromString("$if(user.IsAdmin)[yes]$else[no]$endif", new Person { IsAdmin = true });
        Assert.AreEqual("[yes]", result);
    }

    [TestMethod]
    public void If_ConditionFalse_RendersElseBranch()
    {
        var result = _renderer.RenderFromString("$if(user.IsAdmin)[yes]$else[no]$endif", new Person { IsAdmin = false });
        Assert.AreEqual("[no]", result);
    }

    [TestMethod]
    public void If_WithoutElse_ConditionFalse_RendersNothing()
    {
        var result = _renderer.RenderFromString("a$if(user.IsAdmin)X$endif|b", new Person { IsAdmin = false });
        Assert.AreEqual("a|b", result);
    }

    [TestMethod]
    public void If_Negation_Works()
    {
        var result = _renderer.RenderFromString("$if(!user.IsAdmin)guest$endif", new Person { IsAdmin = false });
        Assert.AreEqual("guest", result);
    }

    [TestMethod]
    public void If_NumericGreaterOrEqual_Works()
    {
        const string t = "$if(user.Age >= 18)[adult]$else[minor]$endif";
        Assert.AreEqual("[adult]", _renderer.RenderFromString(t, new Person { Age = 18 }));
        Assert.AreEqual("[minor]", _renderer.RenderFromString(t, new Person { Age = 17 }));
    }

    [TestMethod]
    public void If_NumericLessAndGreater_Work()
    {
        var model = new Person { Age = 10 };
        Assert.AreEqual("L", _renderer.RenderFromString("$if(user.Age < 20)L$endif", model));
        Assert.AreEqual("", _renderer.RenderFromString("$if(user.Age > 20)G$endif", model));
        Assert.AreEqual("LE", _renderer.RenderFromString("$if(user.Age <= 10)LE$endif", model));
    }

    [TestMethod]
    public void If_NumericEqualityAndInequality_Work()
    {
        var model = new Person { Age = 10 };
        Assert.AreEqual("eq", _renderer.RenderFromString("$if(user.Age == 10)eq$endif", model));
        Assert.AreEqual("ne", _renderer.RenderFromString("$if(user.Age != 11)ne$endif", model));
    }

    [TestMethod]
    public void If_StringEquality_Works()
    {
        var model = new Person { Name = "Ваня" };
        Assert.AreEqual("match", _renderer.RenderFromString("$if(user.Name == 'Ваня')match$endif", model));
        Assert.AreEqual("", _renderer.RenderFromString("$if(user.Name == 'Петя')match$endif", model));
    }

    [TestMethod]
    public void If_NullComparison_Works()
    {
        Assert.AreEqual("none", _renderer.RenderFromString("$if(user.Nick == null)none$endif", new Person { Nick = null }));
        Assert.AreEqual("some", _renderer.RenderFromString("$if(user.Nick != null)some$endif", new Person { Nick = "x" }));
    }

    [TestMethod]
    public void If_BooleanLiteral_Works()
    {
        Assert.AreEqual("Y", _renderer.RenderFromString("$if(true)Y$endif", new Person()));
        Assert.AreEqual("", _renderer.RenderFromString("$if(false)Y$endif", new Person()));
    }

    [TestMethod]
    public void If_EmptyString_IsFalsy()
    {
        Assert.AreEqual("[empty]", _renderer.RenderFromString("$if(user.Name)[full]$else[empty]$endif", new Person { Name = "" }));
    }

    [TestMethod]
    public void If_Collection_EmptyIsFalsyNonEmptyIsTruthy()
    {
        const string t = "$if(Books)[has]$else[empty]$endif";
        Assert.AreEqual("[empty]", _renderer.RenderFromString(t, MakeLibrary()));
        Assert.AreEqual("[has]", _renderer.RenderFromString(t, MakeLibrary(("A", 1))));
    }

    // ---------- $foreach ----------

    [TestMethod]
    public void Foreach_RendersBodyForEveryItem()
    {
        var result = _renderer.RenderFromString("$foreach(b in Books)<li>${b.Name}</li>$endfor", MakeLibrary(("A", 1), ("B", 2)));
        Assert.AreEqual("<li>A</li><li>B</li>", result);
    }

    [TestMethod]
    public void Foreach_EmptyCollection_RendersNothing()
    {
        var result = _renderer.RenderFromString("[$foreach(b in Books)${b.Name}$endfor]", MakeLibrary());
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void Foreach_NullCollection_RendersNothing()
    {
        var model = new Library { Books = null };
        var result = _renderer.RenderFromString("[$foreach(b in Books)${b.Name}$endfor]", model);
        Assert.AreEqual("[]", result);
    }

    [TestMethod]
    public void Foreach_CanUseModelValuesInsideBody()
    {
        var result = _renderer.RenderFromString("$foreach(b in Books)${lib.Title}:${b.Name};$endfor", MakeLibrary(("A", 1), ("B", 2)));
        Assert.AreEqual("Lib:A;Lib:B;", result);
    }

    [TestMethod]
    public void Foreach_LoopVariable_DoesNotLeakOutsideLoop()
    {
        var result = _renderer.RenderFromString("$foreach(b in Books)${b.Name}$endfor|${b.Name}", MakeLibrary(("A", 1), ("B", 2)));
        Assert.AreEqual("AB|", result);
    }

    [TestMethod]
    public void Foreach_OverStringList_Works()
    {
        var model = new { Tags = new[] { "x", "y", "z" } };
        var result = _renderer.RenderFromString("$foreach(t in Tags)${t},$endfor", model);
        Assert.AreEqual("x,y,z,", result);
    }

    // ---------- Вложенность ----------

    [TestMethod]
    public void Nested_ForeachInsideForeach_Works()
    {
        var store = new Store
        {
            Shelves =
            {
                new Shelf { Name = "S1", Books = { new TestBook { Name = "A" }, new TestBook { Name = "B" } } },
                new Shelf { Name = "S2", Books = { new TestBook { Name = "C" } } }
            }
        };

        var result = _renderer.RenderFromString(
            "$foreach(s in Shelves)[${s.Name}:$foreach(b in s.Books)${b.Name},$endfor]$endfor", store);

        Assert.AreEqual("[S1:A,B,][S2:C,]", result);
    }

    [TestMethod]
    public void Nested_IfInsideForeach_Works()
    {
        var result = _renderer.RenderFromString(
            "$foreach(b in Books)$if(b.Year < 1970)${b.Name}*$else${b.Name}$endif;$endfor",
            MakeLibrary(("Солярис", 1961), ("Метро", 2005)));

        Assert.AreEqual("Солярис*;Метро;", result);
    }

    [TestMethod]
    public void Nested_ForeachInsideIf_ThenBranch()
    {
        const string t = "$if(Books)<ul>$foreach(b in Books)<li>${b.Name}</li>$endfor</ul>$else<p>none</p>$endif";
        Assert.AreEqual("<ul><li>A</li></ul>", _renderer.RenderFromString(t, MakeLibrary(("A", 1))));
    }

    [TestMethod]
    public void Nested_ForeachInsideIf_ElseBranch()
    {
        const string t = "$if(Books)<ul>$foreach(b in Books)<li>${b.Name}</li>$endfor</ul>$else<p>none</p>$endif";
        Assert.AreEqual("<p>none</p>", _renderer.RenderFromString(t, MakeLibrary()));
    }

    [TestMethod]
    public void Nested_IfInsideIf_Works()
    {
        const string t = "$if(user.Age >= 18)$if(user.IsAdmin)[admin]$else[user]$endif$else[minor]$endif";
        Assert.AreEqual("[admin]", _renderer.RenderFromString(t, new Person { Age = 20, IsAdmin = true }));
        Assert.AreEqual("[user]", _renderer.RenderFromString(t, new Person { Age = 20, IsAdmin = false }));
        Assert.AreEqual("[minor]", _renderer.RenderFromString(t, new Person { Age = 10, IsAdmin = true }));
    }

    // ---------- Ошибки ----------

    [TestMethod]
    public void Error_IfWithoutEndif_Throws()
    {
        Assert.ThrowsException<FormatException>(() => _renderer.RenderFromString("$if(true)never closed", new Person()));
    }

    [TestMethod]
    public void Error_ForeachWithoutEndfor_Throws()
    {
        Assert.ThrowsException<FormatException>(() => _renderer.RenderFromString("$foreach(b in Books)x", MakeLibrary()));
    }

    [TestMethod]
    public void Error_StrayEndif_Throws()
    {
        Assert.ThrowsException<FormatException>(() => _renderer.RenderFromString("text$endif", new Person()));
    }

    [TestMethod]
    public void Error_StrayElse_Throws()
    {
        Assert.ThrowsException<FormatException>(() => _renderer.RenderFromString("$else", new Person()));
    }

    [TestMethod]
    public void Error_WrongClosingOrder_Throws()
    {
        Assert.ThrowsException<FormatException>(() =>
            _renderer.RenderFromString("$foreach(b in Books)$if(true)$endfor$endif", MakeLibrary()));
    }

    [TestMethod]
    public void Error_NullTemplate_Throws()
    {
        Assert.ThrowsException<ArgumentNullException>(() => _renderer.RenderFromString(null!, new Person()));
    }

    [TestMethod]
    public void Error_NullModel_Throws()
    {
        Assert.ThrowsException<ArgumentNullException>(() => _renderer.RenderFromString("x", null!));
    }

    // ---------- Файлы ----------

    [TestMethod]
    public void RenderFromFile_ReadsTemplateAndRenders()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "<p>${user.Name}</p>");
            Assert.AreEqual("<p>Ваня</p>", _renderer.RenderFromFile(path, new Person { Name = "Ваня" }));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void RenderToFile_WritesResultAndReturnsIt()
    {
        string input = Path.GetTempFileName();
        string output = Path.GetTempFileName();
        try
        {
            File.WriteAllText(input, "<p>${user.Name}</p>");
            string returned = _renderer.RenderToFile(input, output, new Person { Name = "Ваня" });

            Assert.AreEqual("<p>Ваня</p>", returned);
            Assert.AreEqual(returned, File.ReadAllText(output));
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [TestMethod]
    public void RenderFromFile_MissingFile_Throws()
    {
        Assert.ThrowsException<FileNotFoundException>(() =>
            _renderer.RenderFromFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".html"), new Person()));
    }

    // ---------- $raw{...}: вывод без экранирования ----------

    [TestMethod]
    public void RawVariable_IsNotHtmlEncoded()
    {
        var result = _renderer.RenderFromString("$raw{Name}", new Person { Name = "<b>Ваня</b>" });
        Assert.AreEqual("<b>Ваня</b>", result);
    }

    [TestMethod]
    public void Variable_IsStillHtmlEncoded()
    {
        var result = _renderer.RenderFromString("${Name}", new Person { Name = "<b>Ваня</b>" });
        Assert.AreEqual("&lt;b&gt;Ваня&lt;/b&gt;", result);
    }
}
