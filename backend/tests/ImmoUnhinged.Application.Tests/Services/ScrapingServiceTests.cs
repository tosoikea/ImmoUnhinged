using ImmoUnhinged.Application.DTOs;
using ImmoUnhinged.Application.Services;
using ImmoUnhinged.Domain.Common;
using ImmoUnhinged.Domain.Enums;
using ImmoUnhinged.Domain.Interfaces;
using ImmoUnhinged.Domain.ValueObjects;
using NSubstitute;

namespace ImmoUnhinged.Application.Tests.Services;

/// <summary>
/// Unit tests for <see cref="ScrapingService"/>.
/// Tests Strategy resolution, result mapping, and error propagation.
/// </summary>
public sealed class ScrapingServiceTests
{
    private readonly IScrapingAdapter _kensingtonAdapter;
    private readonly ScrapingService _sut;

    public ScrapingServiceTests()
    {
        _kensingtonAdapter = Substitute.For<IScrapingAdapter>();
        _kensingtonAdapter.Source.Returns(PropertySource.Kensington);
        _kensingtonAdapter.CanHandle(Arg.Any<string>()).Returns(false);
        _kensingtonAdapter
            .CanHandle(Arg.Is<string>(u => u.Contains("kensington", StringComparison.OrdinalIgnoreCase)))
            .Returns(true);

        _sut = new ScrapingService(new[] { _kensingtonAdapter });
    }

    [Fact]
    public async Task ScrapeAsync_WithMatchingAdapter_ReturnsSuccess()
    {
        // Arrange
        var rawProperties = CreateSampleProperties();
        _kensingtonAdapter
            .ScrapeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<RawPropertyData>>.Success(rawProperties));

        var request = new ScrapeSearchUrlRequest("https://kensington-international.com/de/de/bochum/suche");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.TotalCount);
        Assert.Equal(PropertySource.Kensington, result.Value.SourcePortal);
        Assert.Equal(2, result.Value.Properties.Count);
        Assert.Equal("Test Property 1", result.Value.Properties[0].Title);
        Assert.Equal(385000m, result.Value.Properties[0].PurchasePrice);
        Assert.Equal(85.5m, result.Value.Properties[0].LivingArea);
    }

    [Fact]
    public async Task ScrapeAsync_WithNoMatchingAdapter_ReturnsFailure()
    {
        // Arrange
        var request = new ScrapeSearchUrlRequest("https://unknown-portal.com/search");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("No scraping adapter found", result.Error);
    }

    [Fact]
    public async Task ScrapeAsync_WhenAdapterFails_PropagatesError()
    {
        // Arrange
        _kensingtonAdapter
            .ScrapeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<RawPropertyData>>.Failure("HTTP 403 Forbidden"));

        var request = new ScrapeSearchUrlRequest("https://kensington-international.com/de/de/bochum/suche");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("HTTP 403", result.Error);
    }

    [Fact]
    public async Task ScrapeAsync_WithEmptyResults_ReturnsSuccessWithZeroProperties()
    {
        // Arrange
        _kensingtonAdapter
            .ScrapeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<RawPropertyData>>.Success(
                Array.Empty<RawPropertyData>()));

        var request = new ScrapeSearchUrlRequest("https://kensington-international.com/de/de/bochum/suche");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.Empty(result.Value.Properties);
    }

    [Fact]
    public async Task ScrapeAsync_WithEmptyUrl_ReturnsFailure()
    {
        // Arrange
        var request = new ScrapeSearchUrlRequest("");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("must not be empty", result.Error);
    }

    [Fact]
    public async Task ScrapeAsync_MapsAttributesToDto_Correctly()
    {
        // Arrange
        var rawProperties = new List<RawPropertyData>
        {
            new(
                PortalId: "K-42",
                Title: "Mapped Property",
                PostalCode: "44787",
                City: "Bochum",
                PropertyType: PropertyType.Mfh,
                SourceUrl: "https://kensington.com/listing/K-42",
                Attributes: new List<ScrapedAttribute>
                {
                    new("purchasePrice", "500000", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("livingArea", "120.5", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("rooms", "4", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("energyClass", "B", AttributeDataType.String, AttributeSource.Scraped)
                }.AsReadOnly(),
                ImageUrls: new List<string> { "https://example.com/img.jpg" }.AsReadOnly())
        }.AsReadOnly();

        _kensingtonAdapter
            .ScrapeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<IReadOnlyList<RawPropertyData>>.Success(rawProperties));

        var request = new ScrapeSearchUrlRequest("https://kensington-international.com/search");

        // Act
        var result = await _sut.ScrapeAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = result.Value.Properties[0];
        Assert.Equal("K-42", dto.PortalId);
        Assert.Equal(500000m, dto.PurchasePrice);
        Assert.Equal(120.5m, dto.LivingArea);
        Assert.Equal(4m, dto.Rooms);
        Assert.Equal("B", dto.Attributes["energyClass"]);
        Assert.Single(dto.ImageUrls);
    }

    private static IReadOnlyList<RawPropertyData> CreateSampleProperties()
    {
        return new List<RawPropertyData>
        {
            new(
                PortalId: "K-001",
                Title: "Test Property 1",
                PostalCode: "44787",
                City: "Bochum",
                PropertyType: PropertyType.Etw,
                SourceUrl: "https://kensington.com/listing/1",
                Attributes: new List<ScrapedAttribute>
                {
                    new("purchasePrice", "385000", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("livingArea", "85.5", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("rooms", "3", AttributeDataType.Decimal, AttributeSource.Scraped)
                }.AsReadOnly(),
                ImageUrls: Array.Empty<string>()),
            new(
                PortalId: "K-002",
                Title: "Test Property 2",
                PostalCode: "44789",
                City: "Bochum",
                PropertyType: PropertyType.Mfh,
                SourceUrl: "https://kensington.com/listing/2",
                Attributes: new List<ScrapedAttribute>
                {
                    new("purchasePrice", "720000", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("livingArea", "210", AttributeDataType.Decimal, AttributeSource.Scraped),
                    new("rooms", "8", AttributeDataType.Decimal, AttributeSource.Scraped)
                }.AsReadOnly(),
                ImageUrls: new List<string> { "https://example.com/img1.jpg" }.AsReadOnly())
        }.AsReadOnly();
    }
}
