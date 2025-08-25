using Syncfusion.Presentation;
using System.Text.Json;
using System.Drawing;

namespace PresentationCreator
{

    public class PresentationExporter
    {
        public enum InputFormat
        {
            PlainText,
            Json,
            CosmosJson,
            Images
        }

        public byte[] Export(string inputContent, InputFormat format)
        {
            if (string.IsNullOrEmpty(inputContent))
            {
                throw new ArgumentException("Input content cannot be null or empty.");
            }

            using IPresentation presentation = Presentation.Create();
            if (presentation.Slides.Count > 0)
            {
                presentation.Slides.RemoveAt(0);
            }

            foreach (var (title, lines) in format switch
            {
                InputFormat.PlainText => ParsePlainText(inputContent),
                InputFormat.Json => ParseJson(inputContent),
                InputFormat.CosmosJson => ParseCosmosJson(inputContent),
                _ => throw new NotSupportedException("Unsupported format."),
            })
            {
                AddSlide(presentation, title, lines);
            }

            using MemoryStream memoryStream = new MemoryStream();
            presentation.Save(memoryStream);
            return memoryStream.ToArray();
        }

        private List<(string Title, List<string> Lines)> ParsePlainText(string text)
        {
            List<(string, List<string>)> list = new List<(string, List<string>)>();
            string? text2 = null;
            List<string> list2 = new List<string>();
            string[] array = text.Split(new string[2] { "\r\n", "\n" }, StringSplitOptions.None);
            foreach (string text3 in array)
            {
                if (text3.Trim().StartsWith("#"))
                {
                    if (text2 != null)
                    {
                        list.Add((text2, new List<string>(list2)));
                        list2.Clear();
                    }

                    text2 = text3.TrimStart('#').Trim();
                }
                else if (!string.IsNullOrWhiteSpace(text3))
                {
                    list2.Add(text3.Trim());
                }
            }

            if (text2 != null)
            {
                list.Add((text2, list2));
            }

            return list;
        }

        private List<(string Title, List<string> Lines)> ParseJson(string json)
        {
            using JsonDocument jsonDocument = JsonDocument.Parse(json);
            if (jsonDocument.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("JSON root must be an array.");
            }

            List<(string, List<string>)> list = new List<(string, List<string>)>();
            foreach (JsonElement item in jsonDocument.RootElement.EnumerateArray())
            {
                string text = "Untitled Slide";
                List<string> list2 = new List<string>();
                foreach (JsonProperty item2 in item.EnumerateObject())
                {
                    if (item2.NameEquals("title"))
                    {
                        text = item2.Value.ToString() ?? text;
                    }
                    else
                    {
                        list2.Add(item2.Name + ": " + ConvertJson(item2.Value));
                    }
                }

                list.Add((text, list2));
            }

            return list;
        }

        private List<(string Title, List<string> Lines)> ParseCosmosJson(string json)
        {
            using JsonDocument jsonDocument = JsonDocument.Parse(json);
            if (!jsonDocument.RootElement.TryGetProperty("Documents", out var value) || value.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Cosmos JSON must have 'Documents' array.");
            }

            List<(string, List<string>)> list = new List<(string, List<string>)>();
            foreach (JsonElement item2 in value.EnumerateArray())
            {
                string? text = null;
                JsonElement value3;
                if (item2.TryGetProperty("Name", out var value2))
                {
                    text = value2.GetString();
                }
                else if (item2.TryGetProperty("id", out value3))
                {
                    text = value3.GetString();
                }

                if (text == null)
                {
                    text = "Untitled Document";
                }

                List<string> item = (from p in item2.EnumerateObject()
                                     where !p.Name.Equals("Name", StringComparison.OrdinalIgnoreCase) && !p.Name.Equals("id", StringComparison.OrdinalIgnoreCase) && !p.Name.StartsWith("_")
                                     select p.Name + ": " + ConvertJson(p.Value)).ToList();
                list.Add((text, item));
            }

            return list;
        }

        private string ConvertJson(JsonElement el)
        {
            return el.ValueKind switch
            {
                JsonValueKind.Object => "{ " + string.Join(", ", from p in el.EnumerateObject()
                                                                 select "\"" + p.Name + "\": " + ConvertJson(p.Value)) + " }",
                JsonValueKind.Array => "[ " + string.Join(", ", el.EnumerateArray().Select(ConvertJson)) + " ]",
                JsonValueKind.String => el.GetString() ?? "",
                _ => el.GetRawText(),
            };
        }

        private void AddSlide(IPresentation presentation, string title, List<string> lines)
        {
            ISlide slide = presentation.Slides.Add(SlideLayoutType.TitleAndContent);
            IShape? shape = slide.Shapes.FirstOrDefault(delegate (ISlideItem s)
            {
                if (s is IShape shape4)
                {
                    IPlaceholderFormat placeholderFormat2 = shape4.PlaceholderFormat;
                    if (placeholderFormat2 == null)
                    {
                        return false;
                    }

                    return placeholderFormat2.Type == PlaceholderType.Title;
                }

                return false;
            }) as IShape;
            IShape? shape2 = slide.Shapes.FirstOrDefault(delegate (ISlideItem s)
            {
                if (s is IShape shape3)
                {
                    IPlaceholderFormat placeholderFormat = shape3.PlaceholderFormat;
                    if (placeholderFormat == null)
                    {
                        return false;
                    }

                    return placeholderFormat.Type == PlaceholderType.Body;
                }

                return false;
            }) as IShape;
            if (shape != null && shape.TextBody != null)
            {
                shape.TextBody.Text = title;
                if (shape.TextBody.Paragraphs.Any() && shape.TextBody.Paragraphs[0].Font != null)
                {
                    shape.TextBody.Paragraphs[0].Font.FontSize = 32f;
                    shape.TextBody.Paragraphs[0].Font.Bold = true;
                }
            }

            if (shape2 == null || shape2.TextBody == null || !lines.Any())
            {
                return;
            }

            ITextBody textBody = shape2.TextBody;
            textBody.Paragraphs.Clear();
            foreach (string line in lines)
            {
                IParagraph paragraph = textBody.Paragraphs.Add();
                paragraph.Text = line;
                paragraph.ListFormat.Type = ListType.Bulleted;
                paragraph.ListFormat.BulletCharacter = '•';
                if (paragraph.Font != null)
                {
                    paragraph.Font.FontSize = 18f;
                }
            }
        }


        public void AddImageSlides(IPresentation presentation, IEnumerable<byte[]> images)
        {
            if (presentation == null)
                throw new ArgumentNullException(nameof(presentation));
            if (images == null)
                throw new ArgumentNullException(nameof(images));

            foreach (var imageBytes in images)
            {
                if (imageBytes == null || imageBytes.Length == 0)
                    continue;

                // Add a blank slide for each image
                ISlide slide = presentation.Slides.Add(SlideLayoutType.Blank);

                // ✅ Get slide size from the slide itself
                ISlideSize slideSize = slide.SlideSize;
                double slideWidth = slideSize.Width;
                double slideHeight = slideSize.Height;

                using (var imageStream = new MemoryStream(imageBytes))
                {
                    // For now, place the image at full slide size (stretched)
                    // If you want proportional scaling, we'll need image dimensions
                    slide.Pictures.AddPicture(imageStream, 0, 0, slideWidth, slideHeight);
                }
            }
        }






    }
}