using System.Globalization;
using Baken.Domain.Assessments;
using Baken.Domain.Incidents;
using Baken.Domain.Suppliers;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Baken.Reporting;

/// <summary>
/// The PDF a company hands to its auditor or board: score, gaps, incidents with their deadlines,
/// suppliers, and whether the audit trail behind it all is intact.
/// </summary>
public sealed class AuditReportDocument(AuditReport report) : IDocument
{
    static AuditReportDocument() =>
        // Free for individuals and for companies with less than USD 1 million of revenue; larger ones need a licence.
        QuestPDF.Settings.License = LicenseType.Community;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"NIS2 compliance report {report.Organisation.Name}",
        Author = "Baken",
        CreationDate = report.GeneratedAt,
    };

    public void Compose(IDocumentContainer container) =>
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(style => style.FontSize(9));
            page.Header().Element(ComposeHeader);
            page.Content().Column(column =>
            {
                ComposeAssessment(column);
                ComposeActions(column);
                ComposeIncidents(column);
                ComposeSuppliers(column);
                ComposeAuditTrail(column);
            });
            page.Footer().Element(ComposeFooter);
        });

    private void ComposeHeader(IContainer container) =>
        container.PaddingBottom(6).Column(column =>
        {
            column.Item().Text("NIS2 compliance report").FontSize(20).SemiBold().FontColor(ReportStyle.Accent);
            column.Item()
                .Text($"{report.Organisation.Name}, {report.Organisation.EnterpriseNumber}")
                .FontSize(11);
            column.Item()
                .Text($"Generated on {Labels.Moment(report.GeneratedAt)} (Brussels time) by {report.GeneratedBy}")
                .FontColor(ReportStyle.Muted);
        });

    private static void ComposeFooter(IContainer container) =>
        container.AlignRight().Text(text =>
        {
            text.DefaultTextStyle(style => style.FontColor(ReportStyle.Muted));
            text.Span("Self-declared information, page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        });

    private void ComposeAssessment(ColumnDescriptor column)
    {
        column.Heading("Self-assessment");
        if (report.Assessment is not { } assessment)
        {
            column.Note("No self-assessment was started yet.");
            return;
        }

        var state = assessment.CompletedAt is null ? "still in progress" : $"completed on {Labels.Moment(assessment.CompletedAt)}";
        column.Note($"{assessment.Framework}, {state}. {assessment.Result.AnsweredCount} of {assessment.Result.ControlCount} controls answered.");
        ComposeScore(column, assessment);
        ComposeCategories(column, assessment);
        ComposeGaps(column, assessment);
    }

    private static void ComposeScore(ColumnDescriptor column, AssessmentSection assessment) =>
        column.Item().PaddingBottom(6).Text(text =>
        {
            var passes = assessment.Result.Passes;
            text.Span($"{Labels.Score(assessment.Result.Total)} / 5").FontSize(18).SemiBold();
            text.Span($"   target {Labels.Score(assessment.Target)}   ");
            text.Span(passes ? "Target reached" : "Target not reached")
                .SemiBold().FontColor(passes ? ReportStyle.Good : ReportStyle.Bad);
        });

    private static void ComposeCategories(ColumnDescriptor column, AssessmentSection assessment) =>
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn(6);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
            });
            table.HeaderCells("Function", "Category", "Score", "Evidence files");

            foreach (var category in assessment.Result.Categories)
            {
                table.Cell(category.Category.Function);
                table.Cell($"{category.Category.Code} {category.Category.Name}");
                table.Cell(Labels.Score(category.Score.Overall));
                table.Cell(CountEvidence(assessment, category).ToString(CultureInfo.InvariantCulture));
            }
        });

    private static int CountEvidence(AssessmentSection assessment, CategoryResult category) =>
        category.Controls.Sum(control => assessment.EvidenceCountByControl.GetValueOrDefault(control.Control.Code));

    private static void ComposeGaps(ColumnDescriptor column, AssessmentSection assessment)
    {
        var gaps = assessment.Result.Controls.Where(control => !control.MeetsTarget).ToList();
        column.Heading("Controls below target");
        if (gaps.Count == 0)
        {
            column.Note("None.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn(7);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
            });
            table.HeaderCells("Control", "Requirement", "Key measure", "Score");

            foreach (var gap in gaps)
            {
                table.Cell(gap.Control.Code);
                table.Cell(gap.Control.Title);
                table.Cell(gap.Control.KeyMeasure ? "Yes" : "No", gap.Control.KeyMeasure ? ReportStyle.Bad : null);
                table.Cell(gap.Answer is null ? "Not answered" : Labels.Score(gap.Score.Overall));
            }
        });
    }

    private void ComposeActions(ColumnDescriptor column)
    {
        column.Heading("Action plan");
        if (report.Actions.Count == 0)
        {
            column.Note("No actions planned.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn(6);
                columns.RelativeColumn(3);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
            });
            table.HeaderCells("Control", "Action", "Owner", "Due", "Status");

            foreach (var action in report.Actions)
            {
                table.Cell(action.ControlCode);
                table.Cell(action.Title);
                table.Cell(action.Owner ?? "Not assigned");
                table.Cell(Labels.Day(action.DueOn));
                table.Cell(Labels.For(action.Status));
            }
        });
    }

    private void ComposeIncidents(ColumnDescriptor column)
    {
        column.Heading("Incidents");
        if (report.Incidents.Count == 0)
        {
            column.Note("No incidents registered.");
            return;
        }

        foreach (var incident in report.Incidents)
        {
            ComposeIncident(column, incident);
        }
    }

    private void ComposeIncident(ColumnDescriptor column, Incident incident)
    {
        column.Item().PaddingTop(6).Text($"{incident.Reference}  {incident.Title}").SemiBold();
        column.Note($"Detected {Labels.Moment(incident.DetectedAt)}. {Labels.For(incident.Significance)}. {incident.Status}. {incident.SignificanceRationale}");

        var milestones = NotificationTimeline.For(incident);
        if (milestones.Count == 0)
        {
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(4);
                columns.RelativeColumn(3);
                columns.RelativeColumn(3);
                columns.RelativeColumn(2);
            });
            table.HeaderCells("Report to the CSIRT", "Due", "Sent", "Result");

            foreach (var milestone in milestones)
            {
                var status = milestone.StatusAt(report.GeneratedAt);
                var isLate = status is MilestoneStatus.SubmittedLate or MilestoneStatus.Overdue;
                table.Cell(Labels.For(milestone.Stage));
                table.Cell(Labels.Moment(milestone.DueAt));
                table.Cell(Labels.Moment(milestone.SubmittedAt));
                table.Cell(Labels.For(status), isLate ? ReportStyle.Bad : null);
            }
        });
    }

    private void ComposeSuppliers(ColumnDescriptor column)
    {
        column.Heading("Suppliers");
        if (report.Suppliers.Count == 0)
        {
            column.Note("No suppliers registered.");
            return;
        }

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(3);
                columns.RelativeColumn(4);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
            });
            table.HeaderCells("Supplier", "Service", "Criticality", "Score", "Risk");

            foreach (var supplier in report.Suppliers)
            {
                table.Cell(supplier.Name);
                table.Cell(supplier.Service);
                table.Cell(supplier.Criticality.ToString());
                table.Cell(supplier.Score is { } score ? $"{score}%" : "-");
                table.Cell(supplier.Risk.ToString(), supplier.Risk == RiskLevel.High ? ReportStyle.Bad : null);
            }
        });
    }

    private void ComposeAuditTrail(ColumnDescriptor column)
    {
        column.Heading("Integrity of the audit trail");
        column.Item()
            .Text(report.Ledger.IsIntact ? "Verified: no entry was changed or removed." : "Verification failed: the audit trail was tampered with.")
            .SemiBold().FontColor(report.Ledger.IsIntact ? ReportStyle.Good : ReportStyle.Bad);
        column.Note(report.Ledger.DigestsChecked == 0
            ? "Only the internal consistency was checked, because no digest was stored outside the database yet."
            : $"Compared with {report.Ledger.DigestsChecked} digests stored outside the database, the latest from {Labels.Moment(report.Ledger.LatestDigestAt)}.");
    }
}
