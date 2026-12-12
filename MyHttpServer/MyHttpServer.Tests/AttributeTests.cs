using MyHttpServer.Framework.Attributes;

namespace MyHttpServer.Tests;

[TestClass]
public class AttributeTests
{
    [TestMethod]
    public void GetAttribute_Constructor_StoresRoute()
    {
        Assert.AreEqual("login", new GetAttribute("login").Route);
    }

    [TestMethod]
    public void PostAttribute_Constructor_StoresRoute()
    {
        Assert.AreEqual("send", new PostAttribute("send").Route);
    }

    [TestMethod]
    public void HttpControllerAttribute_Constructor_StoresRoute()
    {
        Assert.AreEqual("auth", new HttpControllerAttribute("auth").Route);
    }
}
