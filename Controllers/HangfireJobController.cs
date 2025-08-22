using Hangfire;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.HangfireJobScheduleService;

namespace OmniApp.UI.Controllers
{
    public class HangfireJobController : BaseController

    {
        private readonly IHangfireJobService _hangfireService;
        private readonly IBackgroundJobClient _backgroundJobClient;
        private readonly IRecurringJobManager _recurringJobManager;

        public HangfireJobController(IHangfireJobService hangfireService, IBackgroundJobClient backgroundJobClient, IRecurringJobManager recurringJobManager)
        {
            _hangfireService = hangfireService;
            _backgroundJobClient = backgroundJobClient;
            _recurringJobManager = recurringJobManager;
        }

        //[HttpGet]
        //public ActionResult CreateJob()
        //{

        //    _backgroundJobClient.Enqueue(() => _hangfireService.SendEmail("Fire-and-Forgot Job", DateTime.Now.ToLongTimeString()));

        //    return Ok($"Background job Executed Successfully.");
        //}
        //[HttpGet]
        //public ActionResult ScheduleJob()
        //{

        //    _backgroundJobClient.Schedule(() => _hangfireService.SendEmail("Fire-and-Forgot Job", DateTime.Now.ToLongTimeString()), TimeSpan.FromMinutes(5));

        //    return Ok($"Background job Execution Delay for 5 Minutes.");
        //} 


        //[HttpGet]
        //public ActionResult RecurrJob()
        //{

        //    RecurringJob.AddOrUpdate(() => _hangfireService.SendEmail("Fire-and-Forgot Job", DateTime.Now.ToLongTimeString()), Cron.Daily);

        //    return Ok($"Background job Execution Delay for 5 Minutes.");
        //}


        //[HttpGet]
        //public ActionResult AWaitingJob()
        //{
        //    var jobId = BackgroundJob.Enqueue(() => _hangfireService.SendEmail("Fire-and-Forgot Job", DateTime.Now.ToLongTimeString()));
        //    BackgroundJob.ContinueJobWith(jobId, () => Console.WriteLine($"Email Sent Successfully with Id {jobId}"));
        //    return Ok($"Background job Running with Id {jobId}");
        //}

        //[HttpGet]
        //[Route("HangfireJob/Reschedule/{oldJobId}")]
        //public ActionResult RescheduleJob(string oldJobId)
        //{
        //    // Step 1: Delete old job
        //    if (!string.IsNullOrEmpty(oldJobId))
        //    {
        //        BackgroundJob.Delete(oldJobId);
        //    }

        //    // Step 2: Create new scheduled job (hardcoded for 5 minutes delay and jobType)
        //    var jobType = "Rescheduled Job";
        //    var delayMinutes = 5;

        //    var newJobId = _backgroundJobClient.Schedule(
        //        () => _hangfireService.SendEmail(jobType, DateTime.Now.ToLongTimeString()),
        //        TimeSpan.FromMinutes(delayMinutes)
        //    );

        //    return Ok($"Old job '{oldJobId}' canceled. New job '{newJobId}' scheduled with delay of {delayMinutes} minutes.");
        //}

        //[Route("HangfireJob/Delete/{jobId}")]
        //public ActionResult DeleteJob(string jobId)
        //{
        //    if (string.IsNullOrEmpty(jobId))
        //        return BadRequest("Job ID is required.");

        //    var success = BackgroundJob.Delete(jobId);

        //    if (success)
        //        return Ok($"Job '{jobId}' deleted successfully.");
        //    else
        //        return NotFound($"Job '{jobId}' could not be deleted or does not exist.");
        //}


        //// 🔹 Schedule job after 1 minute and redirect
        //public IActionResult ScheduleJob()
        //{
        //    _hangfireService.CreateScheduledJob(
        //        () => Console.WriteLine("⏳ Scheduled job triggered after 1 minute"),
        //        TimeSpan.FromMinutes(1));

        //    return Redirect("/hangfire");
        //}

        //// 🔹 Reschedule a job by ID (you can call with query param: ?jobId=abc123)
        //public IActionResult RescheduleJob(string jobId)
        //{
        //    _hangfireService.RescheduleJob(jobId, TimeSpan.FromMinutes(5));
        //    return Redirect("/hangfire");
        //}

        //// 🔹 Delete a job and redirect
        //public IActionResult DeleteJob(string jobId)
        //{
        //    _hangfireService.DeleteJob(jobId);
        //    return Redirect("/hangfire");
        //}
    }
}
