using System.Text.RegularExpressions;
using FluentAssertions;
using MarkdownParser.Models;
using MarkdownParser.Test.Mocks;
using MarkdownParser.Test.Services;

namespace MarkdownParser.Test;

[TestClass]
public class MarkdownParseStreamSectionsSpecs
{
    [TestMethod]
    public void When_stream_parsing_paragraphs_it_should_output_multiple_text_views_in_good_order()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        List<string> parseResult = new List<string>();
        var markdown = FileReader.ReadFile("Sections.paragraphs.md");

        var mockComponentSupplier = new StringComponentSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        using (var reader = new StringReader(markdown))
        {
            using (var markdownParseStream = new MarkdownParseStream<string>(mockComponentSupplier, reader))
            {
                var output = markdownParseStream.Read(); ;
                while (output != null) // default(string) is NULL
                {
                    parseResult.Add(output);
                    output = markdownParseStream.Read();
                }
            }
        }

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        parseResult.Count.Should().Be(3);
        parseResult[0].Should().StartWith("textview:Paragraphs are");
        parseResult[1].Should().StartWith("textview:2nd paragraph.");
        parseResult[2].Should().StartWith("textview:Note that");
    }

    [TestMethod]
    public void When_stream_parsing_headers_it_should_output_header_views()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        List<string> parseResult = new List<string>();
        var markdown = FileReader.ReadFile("Sections.headers.md");

        var mockComponentSupplier = new StringComponentSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        using (var reader = new StringReader(markdown))
        {
            using (var markdownParseStream = new MarkdownParseStream<string>(mockComponentSupplier, reader))
            {
                var output = markdownParseStream.Read(); ;
                while (output != null) // default(string) is NULL
                {
                    parseResult.Add(output);
                    output = markdownParseStream.Read();
                }
            }
        }

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        parseResult.Count.Should().Be(3);
        parseResult[0].Should().StartWith("headerview:");
        parseResult[1].Should().StartWith("headerview:");
        parseResult[1].Should().StartWith("headerview:");
    }

    [TestMethod]
    public void When_stream_parsing_nested_list_it_should_output_nesting_by_level()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        List<string> parseResult = new List<string>();
        var markdown = FileReader.ReadFile("Sections.nestedlist.md");

        var mockComponentSupplier = new StringComponentSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        using (var reader = new StringReader(markdown))
        {
            using (var markdownParseStream = new MarkdownParseStream<string>(mockComponentSupplier, reader))
            {
                var output = markdownParseStream.Read(); ;
                while (output != null) // default(string) is NULL
                {
                    parseResult.Add(output);
                    output = markdownParseStream.Read();
                }
            }
        }

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        parseResult.Count.Should().Be(1); // just becuase it only outputs a single string

        var listviewCount = Regex.Matches(parseResult[0], "listview>:").Cast<Match>().Count();
        listviewCount.Should().Be(2);

        var splittedViews = parseResult[0].Split(':');
        splittedViews[0].Should().Be("listview>");
        splittedViews[1].Should().Be("-listitemview");
        splittedViews[2].Should().Be("_False.1.1_textview");
        splittedViews[3].Should().Be("item1-listitemview");
        splittedViews[4].Should().Be("_False.1.1_stackview>");
        splittedViews[5].Should().Be("+textview");
        splittedViews[6].Should().Be("item2+listview>");
        splittedViews[7].Should().Be("-listitemview");
        splittedViews[8].Should().Be("_False.2.1_textview");
        splittedViews[9].Should().Be("item2-1-listitemview");
        splittedViews[10].Should().Be("_False.2.1_textview");
        splittedViews[11].Should().Be("item2-2-listitemview");
        splittedViews[12].Should().Be("_False.2.1_textview");
        splittedViews[13].Should().Be("item2-3<listview<stackview<listview");
    }

    [TestMethod]
    public void When_stream_parsing_a_list_it_should_output_a_specific_bullet()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        var markdown = @" 
  * item1
  * item2
  * item3
";
        List<string> parseResult = new List<string>();

        var mockComponentSupplier = new StringComponentSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        using (var reader = new StringReader(markdown))
        {
            using (var markdownParseStream = new MarkdownParseStream<string>(mockComponentSupplier, reader))
            {
                var output = markdownParseStream.Read(); ;
                while (output != null) // default(string) is NULL
                {
                    parseResult.Add(output);
                    output = markdownParseStream.Read();
                }
            }
        }

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        parseResult.Count.Should().Be(1);
        parseResult.First().Should().StartWith("listview>:");

        var listitems = parseResult.First().Substring(parseResult.First().IndexOf("-listitemview") + 1).Split('-');
        listitems.Length.Should().Be(3);
    }

    [DataTestMethod]
    [DataRow("Sections.referencedefinitions.md")]
    [DataRow("TextEmphasis.basic-placeholders.md")]
    [DataRow("Combined.full-example.md")]
    public void When_stream_parsing_it_should_give_the_same_result_as_the_parser(string filepath)
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        var markdown = FileReader.ReadFile(filepath);
        var parserSupplier = new StringComponentSupplier();
        var streamSupplier = new StringComponentSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        var expected = new MarkdownParser<string>(parserSupplier).Parse(markdown);
        var parseResult = ReadAll(streamSupplier, markdown);

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        parseResult.Should().Equal(expected);
        streamSupplier.MarkdownReferenceDefinitions.Should().BeEquivalentTo(parserSupplier.MarkdownReferenceDefinitions);
    }

    [TestMethod]
    public void When_stream_parsing_it_should_publish_reference_definitions_before_creating_views()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        var markdown = FileReader.ReadFile("TextEmphasis.basic-placeholders.md");
        var supplier = new DefinitionCountingSupplier();

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        ReadAll(supplier, markdown);

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        supplier.DefinitionCounts.Should().Equal(3, 3, 3);
    }

    [TestMethod]
    public void When_stream_parsing_with_a_reused_supplier_it_should_clear_old_reference_definitions()
    {
        //-----------------------------------------------------------------------------------------------------------
        // Arrange
        //-----------------------------------------------------------------------------------------------------------
        var supplier = new StringComponentSupplier();
        new MarkdownParser<string>(supplier).Parse(FileReader.ReadFile("Sections.referencedefinitions.md"));
        supplier.MarkdownReferenceDefinitions.Should().HaveCount(1);

        //-----------------------------------------------------------------------------------------------------------
        // Act
        //-----------------------------------------------------------------------------------------------------------
        ReadAll(supplier, "Text without definitions");

        //-----------------------------------------------------------------------------------------------------------
        // Assert
        //-----------------------------------------------------------------------------------------------------------
        supplier.MarkdownReferenceDefinitions.Should().BeEmpty();
    }

    private static List<string> ReadAll(StringComponentSupplier supplier, string markdown)
    {
        var parseResult = new List<string>();

        using var reader = new StringReader(markdown);
        using var markdownParseStream = new MarkdownParseStream<string>(supplier, reader);

        var output = markdownParseStream.Read();
        while (output != null) // default(string) is NULL
        {
            parseResult.Add(output);
            output = markdownParseStream.Read();
        }

        return parseResult;
    }

    private class DefinitionCountingSupplier : StringComponentSupplier
    {
        public List<int> DefinitionCounts { get; } = [];

        public override string CreateTextView(TextBlock textBlock)
        {
            DefinitionCounts.Add(MarkdownReferenceDefinitions?.Length ?? 0);
            return base.CreateTextView(textBlock);
        }
    }
}
