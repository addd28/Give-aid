using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace GiveAid.Api.Data;

public sealed class GiveAidDbContext(DbContextOptions<GiveAidDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecipient> PaymentRecipients => Set<PaymentRecipient>();
    public DbSet<CampaignPartner> CampaignPartners => Set<CampaignPartner>();
    public DbSet<FundEntry> FundEntries => Set<FundEntry>();
    public DbSet<VolunteerOpportunity> VolunteerOpportunities => Set<VolunteerOpportunity>();
    public DbSet<VolunteerApplication> VolunteerApplications => Set<VolunteerApplication>();
    public DbSet<InterviewSchedule> InterviewSchedules => Set<InterviewSchedule>();
    public DbSet<ProjectAdminGrant> ProjectAdminGrants => Set<ProjectAdminGrant>();
    public DbSet<EditorialPost> EditorialPosts => Set<EditorialPost>();
    public DbSet<PaymentAdjustment> PaymentAdjustments => Set<PaymentAdjustment>();
    public DbSet<FundEntryRevision> FundEntryRevisions => Set<FundEntryRevision>();
    public DbSet<ApplicationReviewEvent> ApplicationReviewEvents => Set<ApplicationReviewEvent>();
    public DbSet<InterviewNotification> InterviewNotifications => Set<InterviewNotification>();
    public DbSet<GmailConnection> GmailConnections => Set<GmailConnection>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Ngo> Ngos => Set<Ngo>();
    public DbSet<Cause> Causes => Set<Cause>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<Programme> Programmes => Set<Programme>();
    public DbSet<ProgrammeRegistration> ProgrammeRegistrations => Set<ProgrammeRegistration>();
    public DbSet<ProgrammeUpdate> ProgrammeUpdates => Set<ProgrammeUpdate>();
    public DbSet<GalleryImage> GalleryImages => Set<GalleryImage>();
    public DbSet<ArticleImage> ArticleImages => Set<ArticleImage>();
    public DbSet<Donation> Donations => Set<Donation>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<SupportQuery> SupportQueries => Set<SupportQuery>();
    public DbSet<QueryReply> QueryReplies => Set<QueryReply>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<ContentPage> ContentPages => Set<ContentPage>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // The reference has a deliberate set of 29 indexes, including payment filters.
        configurationBuilder.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");
        modelBuilder.UseCollation("Latin1_General_100_CI_AS_SC");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GiveAidDbContext).Assembly);
    }
}
