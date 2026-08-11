using System.Globalization;
using System.IO;
using System.Linq;
using SkiaSharp;

#pragma warning disable CS0618

namespace DMM_Line.Reports
{
    internal sealed class AnalysisPdfReportDocument(AnalysisPdfReportData data)
    {
        private const float PageWidth = 595f;
        private const float PageHeight = 842f;
        private const float Margin = 28f;
        private const float ContentWidth = PageWidth - (Margin * 2f);
        private const float HeaderHeight = 86f;
        private const float FooterHeight = 24f;
        private const float CardPadding = 14f;
        private const float SectionGap = 16f;
        private const float CardGap = 14f;
        private const float ChartMaxHeight = 250f;

        private static readonly SKColor AccentColor = new(0x00, 0x00, 0x80);
        private static readonly SKColor HeaderFillColor = new(0xF5, 0xF7, 0xFB);
        private static readonly SKColor BorderColor = new(0xDD, 0xE2, 0xEB);
        private static readonly SKColor CardFillColor = new(0xFA, 0xFB, 0xFD);
        private static readonly SKColor MutedTextColor = new(0x5A, 0x5A, 0x5A);
        private static readonly SKColor LightTextColor = new(0x66, 0x66, 0x66);
        private static readonly SKColor TableHeaderFillColor = new(0xEE, 0xF2, 0xFF);
        private static readonly SKColor WhiteColor = SKColors.White;
        private static readonly SKColor BlackColor = SKColors.Black;

        private readonly AnalysisPdfReportData _data = data;
        private SKDocument? _document;
        private SKCanvas? _canvas;
        private int _pageNumber;
        private float _cursorY;

        public void GeneratePdf(string filePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");

            using FileStream output = File.Create(filePath);
            using SKManagedWStream stream = new(output);
            using SKDocument document = SKDocument.CreatePdf(stream);
            _document = document;
            _pageNumber = 0;

            BeginPage();

            int sectionNumber = 1;
            RenderFirstPageSummary(sectionNumber++);
            RenderFigureSection(sectionNumber++, _data.TimeSeriesTitle, _data.TimeSeriesFigures);

            foreach (AnalysisPdfReportSection section in _data.StatisticsSections)
            {
                RenderSectionCard($"{sectionNumber++}. {section.Title}", section.Title, section.ChartBytes, section.Metrics);
            }

            if (_data.DerivedTimeSeriesSection is not null)
            {
                RenderSectionCard(
                    $"{sectionNumber++}. {_data.DerivedTimeSeriesSection.Title}",
                    _data.DerivedTimeSeriesSection.Title,
                    _data.DerivedTimeSeriesSection.ChartBytes,
                    _data.DerivedTimeSeriesSection.Metrics);
            }

            if (_data.DerivedStatisticsSection is not null)
            {
                RenderSectionCard(
                    $"{sectionNumber++}. {_data.DerivedStatisticsSection.Title}",
                    _data.DerivedStatisticsSection.Title,
                    _data.DerivedStatisticsSection.ChartBytes,
                    _data.DerivedStatisticsSection.Metrics);
            }

            foreach (AnalysisPdfReportTable table in _data.AnalysisTables)
            {
                RenderMetricsTableSection($"{sectionNumber++}. {table.Title}", table.Metrics);
            }

            EndPage();
            document.Close();
        }

        private void RenderFirstPageSummary(int sectionNumber)
        {
            IReadOnlyList<AnalysisPdfReportMetric> identificationMetrics = _data.SummaryMetrics.Take(2).ToArray();
            IReadOnlyList<AnalysisPdfReportMetric> statisticalMetrics = _data.SummaryMetrics.Skip(2).ToArray();
            string heading = $"{sectionNumber}. {_data.SummaryTitle}";

            float identificationHeight = MeasureMetricCardHeight(GetSectionCardTitle("identification"), identificationMetrics, ContentWidth);
            float summaryHeight = MeasureMetricCardHeight(string.Empty, statisticalMetrics, ContentWidth);
            float descriptionHeight = HasDescription()
                ? MeasureDescriptionCardHeight()
                : 0f;
            float totalHeight = identificationHeight + SectionGap + MeasureSectionHeadingHeight() + summaryHeight + SectionGap + descriptionHeight;

            EnsurePageSpace(totalHeight);

            DrawMetricCard(
                new SKRect(Margin, _cursorY, Margin + ContentWidth, _cursorY + identificationHeight),
                GetSectionCardTitle("identification"),
                identificationMetrics);
            _cursorY += identificationHeight + SectionGap;

            DrawSectionHeading(heading, AccentColor);
            DrawMetricCard(
                new SKRect(Margin, _cursorY, Margin + ContentWidth, _cursorY + summaryHeight),
                string.Empty,
                statisticalMetrics);
            _cursorY += summaryHeight + SectionGap;

            if (HasDescription())
            {
                RenderDescriptionSection(_data.DescriptionTitle, includeHeading: false);
            }
        }

        private void RenderFigureSection(int sectionNumber, string sectionTitle, IReadOnlyList<AnalysisPdfReportFigure> figures)
        {
            if (figures.Count == 0)
            {
                return;
            }

            float firstCardHeight = MeasureFigureCardHeight(figures[0].Title, LoadImage(figures[0].ChartBytes), figures[0].Metrics, GetAvailableContentHeight());
            EnsurePageSpace(MeasureSectionHeadingHeight() + firstCardHeight + SectionGap);
            DrawSectionHeading($"{sectionNumber}. {sectionTitle}", AccentColor);

            for (int index = 0; index < figures.Count; index++)
            {
                if (index == 1)
                {
                    NextPage();
                }

                AnalysisPdfReportFigure figure = figures[index];
                RenderCard(figure.Title, figure.ChartBytes, figure.Metrics, includeSectionGap: true);
            }
        }

        private void RenderSectionCard(string heading, string cardTitle, byte[]? chartBytes, IReadOnlyList<AnalysisPdfReportMetric> metrics)
        {
            float cardHeight = MeasureFigureCardHeight(cardTitle, LoadImage(chartBytes), metrics, GetAvailableContentHeight());
            EnsurePageSpace(MeasureSectionHeadingHeight() + cardHeight + SectionGap);
            DrawSectionHeading(heading, AccentColor);
            RenderCard(cardTitle, chartBytes, metrics, includeSectionGap: true);
        }

        private void RenderCard(string cardTitle, byte[]? chartBytes, IReadOnlyList<AnalysisPdfReportMetric> metrics, bool includeSectionGap)
        {
            SKCanvas canvas = _canvas ?? throw new InvalidOperationException("A PDF page must be initialized before rendering a card.");
            using SKImage? image = LoadImage(chartBytes);
            float availablePageHeight = GetAvailableContentHeight();
            float cardHeight = MeasureFigureCardHeight(cardTitle, image, metrics, availablePageHeight);

            EnsurePageSpace(cardHeight);
            cardHeight = Math.Min(cardHeight, availablePageHeight);

            SKRect rect = new(Margin, _cursorY, Margin + ContentWidth, _cursorY + cardHeight);
            DrawCardBackground(rect);

            float x = rect.Left + CardPadding;
            float y = rect.Top + CardPadding + 16f;

            using SKPaint titlePaint = CreateTextPaint(13f, AccentColor, true);
            canvas.DrawText(cardTitle, x, y, titlePaint);
            y += 14f;

            if (image is not null)
            {
                y += 8f;
                SKRect imageRect = CreateFittedImageRect(
                    image,
                    rect.Left + 1f,
                    y,
                    rect.Right - 1f,
                    rect.Bottom - CardPadding,
                    ChartMaxHeight);

                using SKPaint imageFrameFillPaint = new() { Color = WhiteColor, Style = SKPaintStyle.Fill, IsAntialias = true };
                using SKPaint imageFrameBorderPaint = new() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true };
                canvas.DrawRect(imageRect, imageFrameFillPaint);
                canvas.DrawRect(imageRect, imageFrameBorderPaint);
                canvas.DrawImage(image, imageRect);
                y = imageRect.Bottom + 12f;
            }
            else
            {
                y += 10f;
                using SKPaint emptyPaint = CreateTextPaint(10f, LightTextColor, false);
                canvas.DrawText(GetNoChartText(), x, y, emptyPaint);
                y += 18f;
            }

            DrawMetricsGrid(
                new SKRect(x, y, rect.Right - CardPadding, rect.Bottom - CardPadding),
                metrics);

            _cursorY = rect.Bottom + (includeSectionGap ? SectionGap : 0f);
        }

        private void RenderMetricsTableSection(string heading, IReadOnlyList<AnalysisPdfReportMetric> metrics)
        {
            int metricIndex = 0;
            bool firstSegment = true;

            while (firstSegment || metricIndex < metrics.Count)
            {
                EnsurePageSpace(MeasureSectionHeadingHeight() + 120f);

                if (firstSegment)
                {
                    DrawSectionHeading(heading, AccentColor);
                }
                else
                {
                    DrawSectionHeading(heading + " (" + GetContinuationText() + ")", AccentColor);
                }

                float top = _cursorY;
                float availableHeight = PageHeight - Margin - FooterHeight - _cursorY;
                float cardHeight = Math.Max(76f, availableHeight - SectionGap);
                float bottomLimit = _cursorY + cardHeight - CardPadding;
                SKRect rect = new(Margin, top, Margin + ContentWidth, _cursorY + cardHeight);
                DrawCardBackground(rect);

                float x = rect.Left + CardPadding;
                float y = rect.Top + CardPadding + 15f;
                using SKPaint titlePaint = CreateTextPaint(13f, AccentColor, true);
                _canvas!.DrawText(heading[(heading.IndexOf(' ') + 1)..], x, y, titlePaint);
                y += 16f;

                metricIndex = DrawMetricsTableRows(
                    metrics,
                    metricIndex,
                    new SKRect(x, y, rect.Right - CardPadding, bottomLimit));

                _cursorY = rect.Bottom + SectionGap;
                firstSegment = false;

                if (metricIndex < metrics.Count)
                {
                    NextPage();
                }
            }
        }

        private void RenderDescriptionSection(string heading, bool includeHeading)
        {
            string description = string.IsNullOrWhiteSpace(_data.Description)
                ? _data.EmptyDescriptionText
                : _data.Description;

            using SKPaint titlePaint = CreateTextPaint(13f, AccentColor, true);
            using SKPaint bodyPaint = CreateTextPaint(10.5f, BlackColor, false);
            string[] lines = WrapText(description, bodyPaint, ContentWidth - (CardPadding * 2f));
            float textHeight = Math.Max(24f, lines.Length * 15f);
            float cardHeight = CardPadding + 24f + textHeight + CardPadding;
            float requiredHeight = includeHeading ? MeasureSectionHeadingHeight() + cardHeight : cardHeight;

            EnsurePageSpace(requiredHeight);
            if (includeHeading)
            {
                DrawSectionHeading(heading, AccentColor);
            }

            SKRect rect = new(Margin, _cursorY, Margin + ContentWidth, _cursorY + cardHeight);
            DrawCardBackground(rect);

            float x = rect.Left + CardPadding;
            float y = rect.Top + CardPadding + 15f;
            _canvas!.DrawText(_data.DescriptionTitle, x, y, titlePaint);
            y += 18f;

            foreach (string line in lines)
            {
                _canvas.DrawText(line, x, y, bodyPaint);
                y += 15f;
            }

            _cursorY = rect.Bottom + SectionGap;
        }

        private int DrawMetricsTableRows(IReadOnlyList<AnalysisPdfReportMetric> metrics, int startIndex, SKRect rect)
        {
            using SKPaint headerPaint = CreateTextPaint(9.5f, AccentColor, true);
            using SKPaint labelPaint = CreateTextPaint(9.5f, BlackColor, true);
            using SKPaint valuePaint = CreateTextPaint(9.5f, BlackColor, false);
            using SKPaint borderPaint = new() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true };
            using SKPaint fillPaint = new() { Color = WhiteColor, Style = SKPaintStyle.Fill, IsAntialias = true };
            using SKPaint headerFillPaint = new() { Color = TableHeaderFillColor, Style = SKPaintStyle.Fill, IsAntialias = true };

            float rowY = rect.Top;
            float labelWidth = rect.Width * 0.46f;
            float valueWidth = rect.Width - labelWidth;

            SKRect headerRect = new(rect.Left, rowY, rect.Right, rowY + 24f);
            _canvas!.DrawRect(headerRect, headerFillPaint);
            _canvas.DrawRect(headerRect, borderPaint);
            _canvas.DrawText(GetInformationLabel(), rect.Left + 8f, rowY + 16f, headerPaint);
            _canvas.DrawText(GetValueLabel(), rect.Left + labelWidth + 8f, rowY + 16f, headerPaint);
            rowY = headerRect.Bottom;

            if (metrics.Count == 0)
            {
                float emptyHeight = 28f;
                if (rowY + emptyHeight <= rect.Bottom)
                {
                    SKRect rowRect = new(rect.Left, rowY, rect.Right, rowY + emptyHeight);
                    _canvas.DrawRect(rowRect, fillPaint);
                    _canvas.DrawRect(rowRect, borderPaint);
                    using SKPaint emptyPaint = CreateTextPaint(9.5f, LightTextColor, false);
                    _canvas.DrawText(GetNoMetricsText(), rect.Left + 8f, rowY + 18f, emptyPaint);
                }

                return startIndex;
            }

            int index = startIndex;
            while (index < metrics.Count)
            {
                AnalysisPdfReportMetric metric = metrics[index];
                string[] labelLines = WrapText(metric.Label, labelPaint, labelWidth - 16f);
                string[] valueLines = WrapText(metric.Value, valuePaint, valueWidth - 16f);
                int maxLines = Math.Max(labelLines.Length, valueLines.Length);
                float rowHeight = Math.Max(28f, (maxLines * 13f) + 10f);

                if (rowY + rowHeight > rect.Bottom)
                {
                    break;
                }

                SKRect rowRect = new(rect.Left, rowY, rect.Right, rowY + rowHeight);
                _canvas.DrawRect(rowRect, fillPaint);
                _canvas.DrawRect(rowRect, borderPaint);
                _canvas.DrawLine(rect.Left + labelWidth, rowY, rect.Left + labelWidth, rowY + rowHeight, borderPaint);

                float textY = rowY + 14f;
                foreach (string line in labelLines)
                {
                    _canvas.DrawText(line, rect.Left + 8f, textY, labelPaint);
                    textY += 12f;
                }

                textY = rowY + 14f;
                foreach (string line in valueLines)
                {
                    _canvas.DrawText(line, rect.Left + labelWidth + 8f, textY, valuePaint);
                    textY += 12f;
                }

                rowY += rowHeight;
                index++;
            }

            return index;
        }

        private void DrawMetricsGrid(SKRect rect, IReadOnlyList<AnalysisPdfReportMetric> metrics)
        {
            if (metrics.Count == 0)
            {
                using SKPaint emptyPaint = CreateTextPaint(9.5f, LightTextColor, false);
                _canvas!.DrawText(GetNoMetricsText(), rect.Left, rect.Top + 14f, emptyPaint);
                return;
            }

            using SKPaint labelPaint = CreateTextPaint(8.8f, MutedTextColor, true);
            using SKPaint valuePaint = CreateTextPaint(9.4f, BlackColor, false);
            using SKPaint fillPaint = new() { Color = CardFillColor, Style = SKPaintStyle.Fill, IsAntialias = true };
            using SKPaint borderPaint = new() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true };

            float columnGap = 10f;
            float columnWidth = (rect.Width - columnGap) / 2f;
            float x = rect.Left;
            float y = rect.Top;

            for (int index = 0; index < metrics.Count; index++)
            {
                AnalysisPdfReportMetric metric = metrics[index];
                bool leftColumn = index % 2 == 0;
                if (!leftColumn)
                {
                    x = rect.Left + columnWidth + columnGap;
                }
                else if (index > 0)
                {
                    x = rect.Left;
                    y += MeasureMetricTileHeight(metrics[index - 1], columnWidth);
                }

                float tileHeight = MeasureMetricTileHeight(metric, columnWidth);
                SKRect tileRect = new(x, y, x + columnWidth, y + tileHeight - 6f);
                _canvas!.DrawRoundRect(tileRect, 5f, 5f, fillPaint);
                _canvas.DrawRoundRect(tileRect, 5f, 5f, borderPaint);

                string[] labelLines = WrapText(metric.Label, labelPaint, columnWidth - 16f);
                string[] valueLines = WrapText(metric.Value, valuePaint, columnWidth - 16f);
                float textY = tileRect.Top + 12f;

                foreach (string line in labelLines)
                {
                    _canvas.DrawText(line, tileRect.Left + 8f, textY, labelPaint);
                    textY += 11f;
                }

                textY += 3f;
                foreach (string line in valueLines)
                {
                    _canvas.DrawText(line, tileRect.Left + 8f, textY, valuePaint);
                    textY += 12f;
                }
            }
        }

        private void DrawMetricCard(SKRect rect, string title, IReadOnlyList<AnalysisPdfReportMetric> metrics)
        {
            DrawCardBackground(rect);

            float x = rect.Left + CardPadding;
            float y = rect.Top + CardPadding + 15f;
            using SKPaint titlePaint = CreateTextPaint(13f, AccentColor, true);
            using SKPaint labelPaint = CreateTextPaint(9.5f, MutedTextColor, true);
            using SKPaint valuePaint = CreateTextPaint(10f, BlackColor, false);

            if (!string.IsNullOrWhiteSpace(title))
            {
                _canvas!.DrawText(title, x, y, titlePaint);
                y += 20f;
            }

            if (metrics.Count == 0)
            {
                using SKPaint emptyPaint = CreateTextPaint(10f, LightTextColor, false);
                _canvas!.DrawText(GetNoMetricsText(), x, y, emptyPaint);
                return;
            }

            foreach (AnalysisPdfReportMetric metric in metrics)
            {
                string[] labelLines = WrapText(metric.Label, labelPaint, rect.Width - (CardPadding * 2f));
                string[] valueLines = WrapText(metric.Value, valuePaint, rect.Width - (CardPadding * 2f));

                foreach (string line in labelLines)
                {
                    _canvas!.DrawText(line, x, y, labelPaint);
                    y += 12f;
                }

                foreach (string line in valueLines)
                {
                    _canvas!.DrawText(line, x, y, valuePaint);
                    y += 13f;
                }

                y += 8f;
            }
        }

        private void DrawSectionHeading(string text, SKColor color)
        {
            SKCanvas canvas = _canvas ?? throw new InvalidOperationException("A PDF page must be initialized before rendering a section heading.");
            using SKPaint titlePaint = CreateTextPaint(14f, color, true);
            using SKPaint dividerPaint = new() { Color = color, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, IsAntialias = true };

            canvas.DrawText(text, Margin, _cursorY + 15f, titlePaint);
            canvas.DrawLine(Margin, _cursorY + 24f, PageWidth - Margin, _cursorY + 24f, dividerPaint);
            _cursorY += 34f;
        }

        private void DrawCardBackground(SKRect rect)
        {
            using SKPaint fillPaint = new() { Color = CardFillColor, Style = SKPaintStyle.Fill, IsAntialias = true };
            using SKPaint borderPaint = new() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1.15f, IsAntialias = true };
            _canvas!.DrawRoundRect(rect, 6f, 6f, fillPaint);
            _canvas.DrawRoundRect(rect, 6f, 6f, borderPaint);
        }

        private void BeginPage()
        {
            _pageNumber++;
            _canvas = _document!.BeginPage(PageWidth, PageHeight);
            _canvas.Clear(WhiteColor);
            if (_pageNumber == 1)
            {
                DrawPageHeader();
                _cursorY = Margin + HeaderHeight + 14f;
                return;
            }

            _cursorY = Margin + 10f;
        }

        private void EndPage()
        {
            if (_canvas is null || _document is null)
            {
                return;
            }

            DrawPageFooter();
            _document.EndPage();
            _canvas = null;
        }

        private void NextPage()
        {
            EndPage();
            BeginPage();
        }

        private void EnsurePageSpace(float requiredHeight)
        {
            float bottomLimit = PageHeight - Margin - FooterHeight;
            if (_cursorY + requiredHeight <= bottomLimit)
            {
                return;
            }

            NextPage();
        }

        private void DrawPageHeader()
        {
            SKRect headerRect = new(Margin, Margin, PageWidth - Margin, Margin + HeaderHeight);

            using SKPaint headerFillPaint = new() { Color = HeaderFillColor, Style = SKPaintStyle.Fill, IsAntialias = true };
            using SKPaint dividerPaint = new() { Color = AccentColor, Style = SKPaintStyle.Stroke, StrokeWidth = 2f, IsAntialias = true };
            using SKPaint titlePaint = CreateTextPaint(22f, AccentColor, true);
            using SKPaint subtitlePaint = CreateTextPaint(10.5f, MutedTextColor, false);
            using SKPaint metadataPaint = CreateTextPaint(9.2f, LightTextColor, false);

            _canvas!.DrawRoundRect(headerRect, 6f, 6f, headerFillPaint);
            _canvas.DrawLine(headerRect.Left, headerRect.Bottom, headerRect.Right, headerRect.Bottom, dividerPaint);

            using SKImage? logo = LoadTrimmedLogoImage(_data.LogoBytes);
            if (logo is not null)
            {
                SKRect logoRect = CreateLogoRect(logo, headerRect.Right - 250f, headerRect.Top + 4f, 234f, 72f);
                _canvas.DrawImage(logo, logoRect);
            }

            _canvas.DrawText(_data.ReportTitle, headerRect.Left + 14f, headerRect.Top + 28f, titlePaint);
            _canvas.DrawText(_data.ReportSubtitle, headerRect.Left + 14f, headerRect.Top + 48f, subtitlePaint);
            _canvas.DrawText(BuildGeneratedLabel(), headerRect.Left + 14f, headerRect.Top + 66f, metadataPaint);
        }

        private void DrawPageFooter()
        {
            using SKPaint footerPaint = CreateTextPaint(8.8f, LightTextColor, false);
            using SKPaint dividerPaint = new() { Color = BorderColor, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, IsAntialias = true };

            float y = PageHeight - Margin - 8f;
            _canvas!.DrawLine(Margin, y - 12f, PageWidth - Margin, y - 12f, dividerPaint);
            _canvas.DrawText(_data.FooterText, Margin, y, footerPaint);

            string pageText = GetPageLabel() + " " + _pageNumber.ToString(CultureInfo.InvariantCulture);
            float width = footerPaint.MeasureText(pageText);
            _canvas.DrawText(pageText, PageWidth - Margin - width, y, footerPaint);
        }

        private float MeasureSectionHeadingHeight() => 34f;

        private float MeasureMetricCardHeight(string title, IReadOnlyList<AnalysisPdfReportMetric> metrics, float width)
        {
            using SKPaint labelPaint = CreateTextPaint(9.5f, MutedTextColor, true);
            using SKPaint valuePaint = CreateTextPaint(10f, BlackColor, false);

            float height = CardPadding + (string.IsNullOrWhiteSpace(title) ? 4f : 24f);
            if (metrics.Count == 0)
            {
                return height + 24f + CardPadding;
            }

            foreach (AnalysisPdfReportMetric metric in metrics)
            {
                height += (WrapText(metric.Label, labelPaint, width - (CardPadding * 2f)).Length * 12f);
                height += (WrapText(metric.Value, valuePaint, width - (CardPadding * 2f)).Length * 13f);
                height += 8f;
            }

            return height + CardPadding;
        }

        private float MeasureFigureCardHeight(string title, SKImage? image, IReadOnlyList<AnalysisPdfReportMetric> metrics, float availablePageHeight)
        {
            float width = ContentWidth;
            float height = CardPadding + 24f + 8f;

            if (image is not null)
            {
                float imageHeight = Math.Min(ChartMaxHeight, availablePageHeight - 120f);
                height += imageHeight + 12f;
            }
            else
            {
                height += 18f;
            }

            height += MeasureMetricsGridHeight(metrics, width);
            height += CardPadding;
            return Math.Min(height, availablePageHeight);
        }

        private float MeasureMetricsGridHeight(IReadOnlyList<AnalysisPdfReportMetric> metrics, float width)
        {
            if (metrics.Count == 0)
            {
                return 18f;
            }

            float columnWidth = (width - 10f) / 2f;
            float height = 0f;

            for (int index = 0; index < metrics.Count; index += 2)
            {
                float leftHeight = MeasureMetricTileHeight(metrics[index], columnWidth);
                float rightHeight = index + 1 < metrics.Count ? MeasureMetricTileHeight(metrics[index + 1], columnWidth) : leftHeight;
                height += Math.Max(leftHeight, rightHeight);
            }

            return height;
        }

        private float MeasureMetricTileHeight(AnalysisPdfReportMetric metric, float width)
        {
            using SKPaint labelPaint = CreateTextPaint(8.8f, MutedTextColor, true);
            using SKPaint valuePaint = CreateTextPaint(9.4f, BlackColor, false);

            int labelLines = WrapText(metric.Label, labelPaint, width - 16f).Length;
            int valueLines = WrapText(metric.Value, valuePaint, width - 16f).Length;
            return Math.Max(40f, 14f + (labelLines * 11f) + 4f + (valueLines * 12f) + 10f);
        }

        private static SKRect CreateFittedImageRect(SKImage image, float left, float top, float right, float bottom, float maxHeight)
        {
            float availableHeight = Math.Max(10f, bottom - top);
            float heightLimit = Math.Min(maxHeight, availableHeight);
            return new SKRect(left, top, right, top + heightLimit);
        }

        private static SKRect CreateLogoRect(SKImage image, float left, float top, float maxWidth, float maxHeight)
        {
            float scale = Math.Min(maxWidth / image.Width, maxHeight / image.Height);
            float width = image.Width * scale;
            float height = image.Height * scale;
            return new SKRect(left, top, left + width, top + height);
        }

        private static SKImage? LoadImage(byte[]? bytes)
        {
            if (bytes is not { Length: > 0 })
            {
                return null;
            }

            using SKData data = SKData.CreateCopy(bytes);
            return SKImage.FromEncodedData(data);
        }

        private static SKImage? LoadTrimmedLogoImage(byte[]? bytes)
        {
            if (bytes is not { Length: > 0 })
            {
                return null;
            }

            using SKData data = SKData.CreateCopy(bytes);
            using SKBitmap? bitmap = SKBitmap.Decode(data);
            if (bitmap is null)
            {
                return null;
            }

            SKRectI bounds = FindOpaqueBounds(bitmap);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return SKImage.FromBitmap(bitmap);
            }

            using SKBitmap trimmed = new(bounds.Width, bounds.Height, bitmap.ColorType, bitmap.AlphaType);
            using SKCanvas canvas = new(trimmed);
            canvas.DrawBitmap(bitmap, bounds, new SKRect(0, 0, bounds.Width, bounds.Height));
            return SKImage.FromBitmap(trimmed);
        }

        private static SKRectI FindOpaqueBounds(SKBitmap bitmap)
        {
            int left = bitmap.Width;
            int top = bitmap.Height;
            int right = -1;
            int bottom = -1;

            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).Alpha == 0)
                    {
                        continue;
                    }

                    if (x < left) left = x;
                    if (y < top) top = y;
                    if (x > right) right = x;
                    if (y > bottom) bottom = y;
                }
            }

            return right < left || bottom < top
                ? SKRectI.Empty
                : new SKRectI(left, top, right + 1, bottom + 1);
        }

        private static SKPaint CreateTextPaint(float textSize, SKColor color, bool bold)
        {
            return new SKPaint
            {
                Color = color,
                TextSize = textSize,
                IsAntialias = true,
                Typeface = bold
                    ? SKTypeface.FromFamilyName("Segoe UI Symbol", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
                    : SKTypeface.FromFamilyName("Segoe UI Symbol")
            };
        }

        private static string[] WrapText(string? text, SKPaint paint, float maxWidth)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return ["-"];
            }

            var lines = text
                .Replace("\r", string.Empty)
                .Split('\n')
                .SelectMany(line => WrapSingleParagraph(line.Trim(), paint, maxWidth))
                .ToArray();

            return lines.Length == 0 ? ["-"] : lines;
        }

        private static IEnumerable<string> WrapSingleParagraph(string text, SKPaint paint, float maxWidth)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                yield return string.Empty;
                yield break;
            }

            string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string currentLine = words[0];

            for (int index = 1; index < words.Length; index++)
            {
                string candidate = currentLine + " " + words[index];
                if (paint.MeasureText(candidate) <= maxWidth)
                {
                    currentLine = candidate;
                    continue;
                }

                yield return currentLine;
                currentLine = words[index];
            }

            yield return currentLine;
        }

        private bool IsPortugueseReport()
            => _data.ReportTitle.Contains("Relat", StringComparison.OrdinalIgnoreCase) ||
               _data.TimeSeriesTitle.Contains("Série", StringComparison.OrdinalIgnoreCase) ||
               _data.DescriptionTitle.Contains("ensaio", StringComparison.OrdinalIgnoreCase);

        private bool HasDescription()
            => !string.IsNullOrWhiteSpace(_data.Description) &&
               !string.Equals(_data.Description.Trim(), _data.EmptyDescriptionText, StringComparison.Ordinal);

        private float MeasureDescriptionCardHeight()
        {
            using SKPaint bodyPaint = CreateTextPaint(10.5f, BlackColor, false);
            string description = string.IsNullOrWhiteSpace(_data.Description)
                ? _data.EmptyDescriptionText
                : _data.Description;
            string[] lines = WrapText(description, bodyPaint, ContentWidth - (CardPadding * 2f));
            return CardPadding + 24f + Math.Max(24f, lines.Length * 15f) + CardPadding;
        }

        private float GetAvailableContentHeight()
            => PageHeight - _cursorY - Margin - FooterHeight;

        private string BuildGeneratedLabel()
            => IsPortugueseReport()
                ? $"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm}"
                : $"Generated on {DateTime.Now:yyyy-MM-dd HH:mm}";

        private string GetPageLabel() => IsPortugueseReport() ? "Página" : "Page";
        private string GetContinuationText() => IsPortugueseReport() ? "continuação" : "continued";
        private string GetInformationLabel() => IsPortugueseReport() ? "Informação" : "Information";
        private string GetValueLabel() => IsPortugueseReport() ? "Valor" : "Value";
        private string GetNoMetricsText() => IsPortugueseReport() ? "Sem métricas calculadas." : "No calculated metrics.";
        private string GetNoChartText() => IsPortugueseReport() ? "Gráfico indisponível." : "Chart unavailable.";

        private string GetSectionCardTitle(string key) => (IsPortugueseReport(), key) switch
        {
            (true, "identification") => "Identificação do ensaio",
            (true, "summary") => "Resumo estatístico",
            (false, "identification") => "Test identification",
            _ => "Statistical summary"
        };
    }

    internal sealed record AnalysisPdfReportData(
        string ReportTitle,
        string ReportSubtitle,
        string FooterText,
        byte[] LogoBytes,
        string SummaryTitle,
        IReadOnlyList<AnalysisPdfReportMetric> SummaryMetrics,
        string TimeSeriesTitle,
        IReadOnlyList<AnalysisPdfReportFigure> TimeSeriesFigures,
        IReadOnlyList<AnalysisPdfReportSection> StatisticsSections,
        AnalysisPdfReportSection? DerivedTimeSeriesSection,
        AnalysisPdfReportSection? DerivedStatisticsSection,
        IReadOnlyList<AnalysisPdfReportTable> AnalysisTables,
        string DescriptionTitle,
        string Description,
        string EmptyDescriptionText);

    internal sealed record AnalysisPdfReportFigure(
        string Title,
        byte[]? ChartBytes,
        IReadOnlyList<AnalysisPdfReportMetric> Metrics);

    internal sealed record AnalysisPdfReportSection(
        string Title,
        byte[]? ChartBytes,
        IReadOnlyList<AnalysisPdfReportMetric> Metrics);

    internal sealed record AnalysisPdfReportTable(
        string Title,
        IReadOnlyList<AnalysisPdfReportMetric> Metrics);

    internal sealed record AnalysisPdfReportMetric(string Label, string Value);
}

#pragma warning restore CS0618
