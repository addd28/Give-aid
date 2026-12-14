using Microsoft.AspNetCore.Mvc;

namespace GiveAid.Api.Infrastructure;

public static class ValidationResponses
{
    public static IActionResult InvalidInput(ActionContext context)
    {
        var errors = context.ModelState.Where(x => x.Value?.Errors.Count > 0).ToDictionary(x => x.Key,
            x => new[] { Message(x.Key.Split('.').Last()) });
        var problem = new ValidationProblemDetails(errors)
            { Status = 400, Title = "Please check the information you entered.", Instance = context.HttpContext.Request.Path };
        ApiMessages.Localize(context.HttpContext, problem);
        return new BadRequestObjectResult(problem);
    }

    private static string Message(string field) => field.ToLowerInvariant() switch
    {
        "email" => "Enter a valid email address with up to 254 characters.",
        "password" => "Passwords must have 12–128 characters when registering and 1–128 characters when signing in.",
        "fullname" => "Full name is required and must not exceed 150 characters.",
        "name" => "Enter a name within the allowed length.",
        "slug" => "Use lowercase English letters, numbers and hyphens for the URL identifier, within the allowed length.",
        "phone" => "Phone numbers may contain up to 25 characters: digits, spaces and + ( ) . -.",
        "organizationname" => "Organization name must not exceed 150 characters.",
        "occupation" => "Occupation must not exceed 100 characters.",
        "description" => "Descriptions must not exceed 30,000 characters for campaigns, 10,000 for NGOs and 1,000 for causes.",
        "title" => "Enter a title with up to 200 characters.",
        "body" or "content" => "Enter text within the allowed length.",
        "ngoid" or "causeid" => "Choose a valid organization and cause.",
        "status" or "updatetype" => "The status or update type is invalid.",
        "startsatutc" or "endsatutc" => "Provide valid activity dates in UTC. The end date must not precede the start date.",
        "donationopensatutc" or "donationclosesatutc" => "Provide both fundraising dates in UTC, with the closing date after the opening date.",
        "targetamount" => "Fundraising Goal must be greater than zero, with up to 16 whole-number digits and 2 decimal places.",
        "acceptsdonations" => "To accept donations, set a target and valid fundraising dates for a campaign that has not been canceled.",
        "currency" or "defaultcurrency" => "Use USD for new payments. Historical VND records retain their original currency.",
        "amount" => "Enter an amount greater than zero, with up to 16 whole-number digits and 2 decimal places.",
        "programmeid" or "generalcauseid" => "Choose exactly one valid campaign or cause.",
        "idempotencykey" => "The request identifier must have 16–64 ASCII letters, digits, hyphens or underscores. Please start a new request.",
        "message" => "Messages may contain up to 500 characters for registrations or donations and 1,000 for invitations.",
        "subject" => "Enter a subject with up to 200 characters.",
        "recipientemail" => "Enter a valid recipient email with up to 254 characters.",
        "programmeupdateid" => "Choose exactly one valid campaign or update for this photo.",
        "file" => "Choose a valid PNG or JPEG image, up to 5 MB.",
        "caption" => "Photo captions must not exceed 300 characters.",
        "cardtype" => "Choose a credit or debit test card.",
        "holder" => "The test cardholder name must have 2–100 characters.",
        "number" => "The test card number is invalid. Use one of the listed test cards.",
        "expirymonth" or "expiryyear" => "The test card expiry month or year is invalid.",
        "cvv" => "The test CVV must have exactly 3 digits.",
        "contactemail" => "Enter a valid contact email with up to 254 characters.",
        "sitename" => "Enter a website name with up to 150 characters.",
        "displayorder" => "Display order must be a non-negative whole number.",
        "page" => "Page number must be between 1 and 1,000,000.",
        "pagesize" => "Page size must be between 1 and 50.",
        "search" => "Search terms must not exceed 100 characters.",
        "rowversion" => "Please reload your profile before saving.",
        "logourl" or "imageurl" or "websiteurl" or "coverimageurl" or "photourl" => "Enter an http or https URL with up to 500 characters.",
        "address" => "Address must not exceed 300 characters.",
        _ => "Check for missing, unsupported or incorrectly formatted information."
    };
}
