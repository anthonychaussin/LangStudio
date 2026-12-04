using LangStudio.TranslationEngine;

namespace LangStudioTests.TranslationEngine
{
    [TestClass]
    public class TranslationEngineExceptionTests
    {
        [TestMethod]
        public void Constructor_Should_SetMessage()
        {
            var exception = new TranslationEngineException("translation error");

            Assert.AreEqual("translation error", exception.Message);
            Assert.IsNull(exception.InnerException);
        }

        [TestMethod]
        public void Constructor_Should_SetInnerException()
        {
            var inner = new InvalidOperationException("inner");
            var exception = new TranslationEngineException("translation error", inner);

            Assert.AreEqual("translation error", exception.Message);
            Assert.AreSame(inner, exception.InnerException);
        }
    }
}
