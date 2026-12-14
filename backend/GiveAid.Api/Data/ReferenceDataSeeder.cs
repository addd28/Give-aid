using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Data;

public static class ReferenceDataSeeder
{
    // Called by EF's migration seeding hooks under the migration lock, never by an API request.
    // Natural keys make reruns additive and preserve content that an administrator has edited.
    public static async Task SeedAsync(GiveAidDbContext context, CancellationToken cancellationToken = default)
    {
        await using var transaction = context.Database.CurrentTransaction is null
            ? await context.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var now = DateTime.UtcNow;

        (string Name, string Slug, string Description, int Order)[] causes =
        [
            ("Children", "children", "Care and protection for children.", 10),
            ("People with Disabilities", "disabled", "Accessible services and inclusion in community life.", 20),
            ("Education", "education", "Scholarships, learning materials and educational opportunities.", 30),
            ("Older People", "elderly", "Care and support for older people.", 40),
            ("Employment", "employment", "Skills training and livelihood support.", 50),
            ("Environment", "environment", "Environmental protection and sustainable development.", 60),
            ("Health", "health", "Community health care and support.", 70),
            ("Women", "women", "Health, livelihoods and opportunities for women.", 80),
            ("Youth", "youth", "Skills development and community activities for young people.", 90)
        ];
        var existingCauses = await context.Causes.ToDictionaryAsync(x => x.Slug, cancellationToken);
        foreach (var cause in causes)
        {
            if (existingCauses.ContainsKey(cause.Slug)) continue;
            var entity = new Cause
            {
                Name = cause.Name, Slug = cause.Slug, Description = cause.Description, DisplayOrder = cause.Order
            };
            context.Causes.Add(entity);
            existingCauses.Add(cause.Slug, entity);
        }
        await context.SaveChangesAsync(cancellationToken);

        (string Name, string Slug, string Email)[] ngos =
        [
            ("[Simulation] Education NGO", "ngo-giao-duc-mau", "education@example.invalid"),
            ("[Simulation] Community Health NGO", "ngo-suc-khoe-mau", "health@example.invalid")
        ];
        var existingNgos = await context.Ngos.ToDictionaryAsync(x => x.Slug, cancellationToken);
        foreach (var ngo in ngos)
        {
            if (existingNgos.ContainsKey(ngo.Slug)) continue;
            var entity = new Ngo
            {
                Name = ngo.Name, Slug = ngo.Slug, Email = ngo.Email,
                Description = "Fictional organization for development and testing. This is not a real NGO profile."
            };
            context.Ngos.Add(entity);
            existingNgos.Add(ngo.Slug, entity);
        }
        await context.SaveChangesAsync(cancellationToken);

        (string Title, string Slug, string Ngo, string Cause, string Description, int Days, decimal Target)[] programmes =
        [
            ("[Simulation] Back to School", "tiep-buoc-den-truong-mau",
                "ngo-giao-duc-mau", "education",
                "Fictional education activity for exploring Give-AID. This entry does not describe verified donations or real-world outcomes.", 14, 2_500m),
            ("[Simulation] Community Health", "suc-khoe-cong-dong-mau",
                "ngo-suc-khoe-mau", "health",
                "Fictional community health activity for exploring Give-AID. This entry does not describe verified donations or real-world outcomes.", 21, 1_500m)
        ];
        var existingProgrammes = await context.Programmes.Select(x => x.Slug).ToListAsync(cancellationToken);
        foreach (var programme in programmes)
        {
            if (existingProgrammes.Contains(programme.Slug)) continue;
            context.Programmes.Add(new Programme
            {
                Title = programme.Title, Slug = programme.Slug, Description = programme.Description,
                NgoId = existingNgos[programme.Ngo].Id, CauseId = existingCauses[programme.Cause].Id,
                Location = "Illustrative location", StartsAtUtc = now.AddDays(programme.Days),
                EndsAtUtc = now.AddDays(programme.Days + 1), Status = ProgrammeStatus.Upcoming,
                AcceptsDonations = true, DonationOpensAtUtc = now, DonationClosesAtUtc = now.AddDays(programme.Days - 1),
                Currency = "USD", TargetAmount = programme.Target
            });
        }
        await context.SaveChangesAsync(cancellationToken);

        (string Slug, string Title, string Body)[] pages =
        [
            ("about-us", "About Us", "Every act of generosity can create an opportunity. Give-AID is a place to explore charitable organizations, find a campaign that matters to you and discover ways to support your community.\n\nWe connect interest with action across education, health, the environment and support for people in vulnerable situations. Start by reading a campaign story, sharing its link, registering your interest or exploring the donation process.\n\nA clear journey\nEach campaign brings together its organizer, goal, activity dates, updates and public donation history. Only payments confirmed as successful by the system contribute to fundraising progress. Donors can choose to hide their names in public listings.\n\nTake part in your own way\nYou can contribute time, share skills, introduce a campaign to a friend or ask a question before deciding to participate. Members can follow their activities and private support conversations in their accounts.\n\nAbout this version\nGive-AID currently runs as a learning environment. Records marked [Simulation] are fictional, and payments are simulated: no real money is charged. Sourced reference activities are presented separately. Their inclusion does not establish a partnership or authorize Give-AID to raise funds on behalf of the named organization."),
            ("what-we-do", "What We Do", "Give-AID helps people explore and take part in community activities, from discovering a cause to following published campaign information.\n\nExplore causes that matter to you\nFind campaigns by name, cause or status. Each campaign identifies one organizing NGO and one cause so you can understand who is responsible and what the activity aims to support.\n\nFollow a campaign in one place\nCampaign pages bring together stories, dates, photos, fundraising progress and published updates. Public donation history provides search, filters and exports while protecting contact details and private account information.\n\nChoose how to participate\nGuests can explore the donation process without creating an account. Members can register their interest, view their own history and exchange private messages with support. Share opens a Gmail draft or lets you copy a public campaign link.\n\nKeep information current\nAdministrators can edit campaigns, publish updates, answer questions, review registrations and manage organization profiles. Draft content stays private. Fund-use information should be published only when supported by suitable records; the platform does not invent expenses or receipts.\n\nActivities and transactions marked [Simulation] are for exploring the application. They are not real fundraising or events."),
            ("our-mission", "Our Mission", "Give-AID aims to make community participation accessible, informed and respectful of everyone involved.\n\nMake it easy to begin\nClear campaign information helps both newcomers and experienced supporters decide how to take part. Reading a story, asking a question or sharing a useful link can be a first step.\n\nSupport informed choices\nOrganisation details, goals, dates and published updates belong together. Fundraising progress reflects payments confirmed by the system. Reference information and fictional simulations must be clearly identified.\n\nRespect privacy\nDonors can hide their names in public history. Email addresses, support conversations and private account records are not promotional content and are not shared with other members.\n\nRecognise different contributions\nTime, skills and community connections matter alongside financial support. Give-AID helps people explore a form of participation suited to their circumstances and availability."),
            ("our-team", "Our Team", "A thoughtful community experience involves several roles: preparing information, coordinating activities, supporting members and maintaining the platform.\n\nCampaign coordination\nOrganise campaign information, follow plans and prepare updates so supporters can understand each activity.\n\nSupport for participants\nAnswer questions, explain participation steps and communicate through private member conversations. Guidance should be clear and suited to the situation.\n\nCommunity and platform operations\nCoordinate expressions of interest, maintain the application and help keep published information accurate.\n\nThe profiles below come from the published team directory. Profiles marked [Simulation] are fictional characters used to explore the interface and administration process. They do not represent actual staff. Administrator action required: add verified staff profiles before operating this website as a real service."),
            ("career-with-us", "Get Involved", "You can begin with the time and resources available to you. Explore a campaign, read its goals and activity dates, and decide whether you would like to learn more.\n\nRegister your interest\nSelect Register Your Interest on a campaign that is still accepting registrations. Sign in to describe your interests and the support you can offer. Review decisions appear under My Activities.\n\nShare time and skills\nExplain the tasks you would like to help with, such as preparing learning materials, organizing supplies or supporting an activity. The coordinator must confirm arrangements and responsibilities for the campaign.\n\nInvite a friend\nOn a campaign page, select Share, then Invite via Gmail or Copy Link. In Gmail, choose the recipient and select Send yourself. Share published information accurately and respect the recipient's choice.\n\nAsk before deciding\nUse My Questions in your account to ask about participation or suggest a collaboration. You can return to the private conversation to read replies.\n\nSimulation campaigns do not run real events. This page explains how to participate through the platform; it is not a job advertisement or a promise that every application will be accepted. Administrator action required: publish verified opportunities and eligibility details when available."),
            ("our-achievements", "Our Achievements", "Give-AID currently provides a connected application experience for discovering campaigns, exploring donations and following published information.\n\nA connected journey\nCampaign listings, detail pages, donation steps, account history and public updates use the same campaign records.\n\nPublic information with privacy protection\nDonation history supports search, filters and public exports. Anonymous donors' names stay hidden, and public exports do not include private contact details or support conversations.\n\nMore ways to participate\nMembers can register their interest, ask questions and share a campaign through Gmail. Administrators can review these interactions through the existing management tools.\n\nDescribe results accurately\nThese are product capabilities, not claims of social impact. Amounts in simulation records come from simulated payments and must not be presented as real funds raised, people helped or completed projects. Administrator action required: provide verified outcomes, dates and supporting sources before publishing impact claims."),
            ("our-supporters", "Our Supporters", "Community activities can be supported through knowledge, time, supplies, coordination and personal connections.\n\nWays to contribute\nParticipants may help with communication, learning materials, transport, professional advice or organizing an activity. Roles and arrangements need to be discussed and confirmed before they are announced.\n\nRecognise support respectfully\nGive-AID keeps NGO profiles, partner profiles and donor history separate. A reference listing does not create a partnership, and donors' anonymity choices remain protected.\n\nPublished supporter profiles\nThe list below comes from partner records published by an administrator. Profiles marked [Simulation] and their illustrative logos are fictional. They show how profiles are displayed and managed; they do not confirm real sponsorship or collaboration.\n\nAdministrator action required: add approved partner names, descriptions, logos and website links after the organizations have confirmed the relationship."),
            ("read-about-us", "Read About Us", "Give-AID is built around a simple idea: clear information and accessible participation can help people turn interest into action.\n\nBegin by learning\nRead a campaign's story, learn about its organizing NGO, review its goals and ask questions. Take time to check the published information before deciding to participate.\n\nFollow the journey\nThe Story, Updates and Donations tabs bring published campaign information together. Signed-in members can view their own donation history, registrations and private support conversations. Sharing always uses the selected campaign's public URL.\n\nAbout the current environment\nGive-AID is a learning application. Records marked [Simulation], fictional profiles and simulated payments allow its workflows to be explored without real money. Sourced reference activities do not mean that Give-AID represents or partners with the organizations mentioned.\n\nExplore further\nVisit What We Do for platform features, Our Mission for its aims, Our Team and Our Supporters for published profiles, or Get Involved for participation guidance. Use My Questions in your account to ask for help and follow the reply."),
            ("help-centre", "help-centre", "How do I donate?\nOpen a campaign and select Donate Now, or use Donate to choose a campaign or cause. Enter your name, contact email and amount, then continue to the simulated payment step. This version does not charge real money. Use only the test cards listed on the payment screen.\n\nDo I need an account?\nGuests can donate without signing in. Keep the private donation link: guest donations do not appear automatically in an account, even if the email address matches. Members can view their own donations under My Donations.\n\nCan I hide my name?\nSelect the option to hide your name from the public donation history. The donor contact details remain available only to authorized administrators and the person with access to the donation.\n\nHow do I invite someone?\nSelect Share on a campaign page, then Invite via Gmail or Copy Link. Gmail opens a draft with the campaign title and public URL. Choose your recipient and send it in Gmail. Opening the draft does not confirm that an email was sent.\n\nHow do I participate or ask for help?\nSign in and select Register Your Interest on an eligible campaign. View decisions under My Activities. Use My Questions for a private support conversation.\n\nWhat if a payment result is pending?\nKeep the existing donation and select Check Result. Wait for the server to confirm the outcome before creating another payment attempt. Only confirmed successful payments contribute to the displayed totals.\n\nWhere can I find campaign updates?\nOpen a campaign and select Updates to read published progress reports and results. Draft updates are not visible on the public website."),
            ("contact-us", "contact-us", "For help using Give-AID, sign in and open My Questions to start a private support conversation. You can return to the same conversation to read replies or provide more information.\n\nBefore asking about a campaign, read its story, dates and published updates. Include the campaign title when explaining your question. Do not include passwords, payment card details or private donation access links in your message.\n\nAdministrator action required: the official contact email, telephone number and postal address have not been verified. Add approved contact details under Administration → Website Settings before using this website as a real service. An address ending in .invalid is reserved for testing and cannot receive email.")
        ];
        var existingPages = await context.ContentPages.Select(x => x.Slug).ToListAsync(cancellationToken);
        foreach (var page in pages)
        {
            if (existingPages.Contains(page.Slug)) continue;
            context.ContentPages.Add(new ContentPage
            {
                Slug = page.Slug, Title = page.Title, Body = page.Body, IsPublished = true, PublishedAtUtc = now
            });
        }
        if (!await context.SiteSettings.AnyAsync(x => x.Id == 1, cancellationToken))
        {
            context.SiteSettings.Add(new SiteSetting
            {
                Id = 1, DefaultCurrency = "USD", SiteName = "GIVE-AID", ContactEmail = "contact@example.invalid",
                ContactContent = "Official contact details have not been verified. For help using this learning environment, sign in and open My Questions. An administrator must add approved contact information before this website is used as a real service."
            });
        }
        await context.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
    }
}
