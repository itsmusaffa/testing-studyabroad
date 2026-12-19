using Microsoft.AspNetCore.Mvc;
namespace StudyAbroadSystem.Controllers;

public record FaqEntry(string Question, string Answer, string Controller, string Action, string LinkText);
public class FaqController : Controller
{
    private static readonly FaqEntry[] Entries =
    [
        new("Are the institutions real?", "The catalogue institutions, programmes, scholarships and mentor profiles are fictional samples. Do not use them as education advice.", "Catalog", "Index", "View the sample catalogue"),
        new("How do I confirm my account?", "Registration requires configured email. Open the confirmation link and use the confirmation form; you can request another link if needed.", "Account", "ResendConfirmation", "Request a confirmation link"),
        new("How do I recover my password?", "Use the password recovery form. Delivery requires the administrator to configure email, and requests are subject to a cooldown.", "Account", "ForgotPassword", "Request password recovery"),
        new("Can I submit an application here?", "The application tracker stores your self-reported notes. It does not submit or verify an application with an institution.", "Applications", "Index", "Open the application tracker (Student sign-in required)"),
        new("Can I request a tutor session?", "Students can request a session with an opt-in tutor; the tutor must accept it. Fictional in-app messages are available on accepted sessions. Payment and email notifications are not available.", "Tutors", "Index", "View opt-in tutors (sign-in required)"),
        new("What happens to session messages?", "If a session closes, its thread is hidden. Rescheduling starts a separate conversation when accepted; earlier messages remain stored. Senders may delete their own messages; in-app notices, copies and backups remain. These protections are unverified. Use fictional text only.", "BookingMessages", "MySent", "Manage your sent session messages (sign-in required)"),
        new("Are practice results official?", "Practice records are self-reported, and the short arithmetic exercise is fictional. Neither is an official test result or admission assessment.", "Practice", "Index", "Open the practice tracker (Student sign-in required)"),
        new("Are documents uploaded?", "The document list stores metadata only; it does not upload, validate or submit a file. Do not enter sensitive information.", "Documents", "Index", "Open document metadata (Student sign-in required)"),
        new("Does this decide my eligibility?", "No. The comparison uses values you enter and does not contain verified admission requirements. Check current criteria directly with the relevant institution.", "Eligibility", "Index", "Open personal comparison (Student sign-in required)"),
        new("How do alumni connections work?", "Signed-in users can view opt-in alumni profiles. Students can request a connection; alumni can accept or decline. Accepted connections can use private in-app messaging; disconnecting removes access but does not delete stored messages.", "Alumni", "Index", "Open the alumni directory (sign-in required)")
    ];
    [HttpGet] public IActionResult Index(string? q)
    {
        q = q?.Trim(); if (q?.Length > 100) q = q[..100];
        ViewBag.Query = q;
        return View(string.IsNullOrWhiteSpace(q) ? Entries : Entries.Where(x => x.Question.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Answer.Contains(q, StringComparison.OrdinalIgnoreCase)).ToArray());
    }
}
