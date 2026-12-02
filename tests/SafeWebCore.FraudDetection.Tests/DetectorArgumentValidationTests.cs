using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SafeWebCore.FraudDetection.Abstractions;
using SafeWebCore.FraudDetection.Detection;
using SafeWebCore.FraudDetection.Infrastructure;
using SafeWebCore.FraudDetection.Options;

using ExtOptions = Microsoft.Extensions.Options.Options;

#pragma warning disable CS0618

namespace SafeWebCore.FraudDetection.Tests;

/// <summary>
/// Null-argument guards of both detectors' constructors and <c>Analyze</c>.
/// </summary>
public sealed class DetectorArgumentValidationTests
{
    [Fact]
    public void GeoResolverConstructorRejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new GeoCulturalConsistencyDetector(
                (IFraudDetectionOptionsResolver)null!,
                NullLogger<GeoCulturalConsistencyDetector>.Instance,
                new RecordingPenTestSender());
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new GeoCulturalConsistencyDetector(
                new StubOptionsResolver(new FraudDetectionOptions()),
                null!,
                new RecordingPenTestSender());
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new GeoCulturalConsistencyDetector(
                new StubOptionsResolver(new FraudDetectionOptions()),
                NullLogger<GeoCulturalConsistencyDetector>.Instance,
                null!);
        });
    }

    [Fact]
    public void GeoDirectConstructorRejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new GeoCulturalConsistencyDetector(
                (GeoCulturalConsistencyOptions)null!,
                NullLogger<GeoCulturalConsistencyDetector>.Instance);
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new GeoCulturalConsistencyDetector(new GeoCulturalConsistencyOptions(), null!);
        });
    }

    [Fact]
    public void GeoAnalyzeRejectsNull()
    {
        var detector = new GeoCulturalConsistencyDetector(
            new GeoCulturalConsistencyOptions(),
            NullLogger<GeoCulturalConsistencyDetector>.Instance);

        Assert.Throws<ArgumentNullException>(() => { _ = detector.Analyze(null!); });
    }

    [Fact]
    public void WesternResolverConstructorRejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new WesternImpersonationDetector(
                (IFraudDetectionOptionsResolver)null!,
                NullLogger<WesternImpersonationDetector>.Instance,
                new RecordingPenTestSender());
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new WesternImpersonationDetector(
                new StubOptionsResolver(new FraudDetectionOptions()),
                null!,
                new RecordingPenTestSender());
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new WesternImpersonationDetector(
                new StubOptionsResolver(new FraudDetectionOptions()),
                NullLogger<WesternImpersonationDetector>.Instance,
                null!);
        });
    }

    [Fact]
    public void WesternLegacyConstructorRejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new WesternImpersonationDetector(
                (IOptions<WesternDetectorOptions>)null!,
                NullLogger<WesternImpersonationDetector>.Instance);
        });

        Assert.Throws<ArgumentNullException>(() =>
        {
            _ = new WesternImpersonationDetector(
                ExtOptions.Create(new WesternDetectorOptions()),
                null!);
        });
    }

    [Fact]
    public void WesternAnalyzeRejectsNull()
    {
        var detector = new WesternImpersonationDetector(
            ExtOptions.Create(new WesternDetectorOptions()),
            NullLogger<WesternImpersonationDetector>.Instance);

        Assert.Throws<ArgumentNullException>(() => { _ = detector.Analyze(null!); });
    }
}
