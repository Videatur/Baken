using Baken.Domain.Common;
using Baken.Domain.Evidence;

namespace Baken.Domain.Tests.Evidence;

public class EvidenceFileTests
{
    private static readonly byte[] Pdf = "%PDF-1.7 content"u8.ToArray();

    [Fact]
    public void A_file_gets_its_real_type_and_a_fingerprint()
    {
        var file = Upload("Backup report.PDF", Pdf);

        file.ContentType.ShouldBe("application/pdf");
        file.Sha256.Length.ShouldBe(64);
    }

    [Theory]
    [InlineData("tool.exe")]
    [InlineData("page.html")]
    [InlineData("no-extension")]
    public void Other_file_types_are_refused(string name) =>
        Should.Throw<DomainException>(() => Upload(name, Pdf));

    [Fact]
    public void Content_has_to_match_the_extension() =>
        Should.Throw<DomainException>(() => Upload("report.pdf", "MZ executable"u8.ToArray()));

    [Theory]
    [InlineData("../../etc/report.pdf")]
    [InlineData(@"C:\Users\an\report.pdf")]
    public void Folders_are_dropped_from_the_name(string name) =>
        Upload(name, Pdf).FileName.ShouldBe("report.pdf");

    [Fact]
    public void Empty_and_oversized_files_are_refused()
    {
        Should.Throw<DomainException>(() => Upload("report.pdf", []));
        Should.Throw<DomainException>(() => Upload("report.pdf", new byte[EvidenceFile.MaximumSizeInBytes + 1]));
    }

    private static EvidenceFile Upload(string name, byte[] content) =>
        EvidenceFile.Create(Guid.NewGuid(), "PR.DS-11.1", name, content, "An", DateTimeOffset.UnixEpoch);
}
