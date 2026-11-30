namespace Uno.Themes.MaterialTokens.Tests;

[TestClass]
public class Given_TextFiles
{
	[TestMethod]
	public void When_OnlyLineEndingsDiffer_Then_TheTextsAreTheSame()
	{
		// git checks a file out with CRLF under core.autocrlf and with LF on a Linux CI agent.
		Assert.IsTrue(TextFiles.Same("<a>\r\n\t<b />\r\n</a>\r\n", "<a>\n\t<b />\n</a>\n"));
		Assert.IsFalse(TextFiles.Same("<a>\n</a>\n", "<a>\n</a>"));
	}

	[TestMethod]
	[DataRow("\r\n")]
	[DataRow("\n")]
	public void When_AnExistingFileIsRewritten_Then_ItKeepsItsLineEndings(string newLine)
	{
		var path = Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
		try
		{
			File.WriteAllText(path, $"old{newLine}");

			TextFiles.Write(path, "a\nb\n");

			Assert.AreEqual($"a{newLine}b{newLine}", File.ReadAllText(path));
		}
		finally
		{
			File.Delete(path);
		}
	}
}
