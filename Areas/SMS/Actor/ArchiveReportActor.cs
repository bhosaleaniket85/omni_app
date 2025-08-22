using Akka.Actor;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.RepoInterfaces;


namespace OmniApp.UI.Areas.SMS.Actors
{
    public class ArchiveReportActor : ReceiveActor
    {
        private readonly IArchiveService _archiveService;
        private readonly IUsersService _usersService;

        public ArchiveReportActor(IArchiveService archiveService, IUsersService usersService)
        {
            _archiveService = archiveService;
            _usersService = usersService;

            // Receives a GenerateReportRequest message and handles it with HandleGenerateReportAsync
            ReceiveAsync<GenerateReportRequest>(async message => Sender.Tell(await HandleGenerateReportAsync(message)));
        }

        private async Task<List<SmsArchiveData>> HandleGenerateReportAsync(GenerateReportRequest request)
        {
            // Fetch user information based on the provided username
            var user = await _usersService.GetUserByUserNameAsync(request.UserName);
            // Fetch the SMS archive data for the given user and date range
            return await _archiveService.ReadSmsArchiveDataInRange(user.UserId, request.FromDate, request.ToDate);
        }
    }

    // Message to request report generation
    public class GenerateReportRequest
    {
        public string UserName { get; }
        public string FromDate { get; }
        public string ToDate { get; }

        public GenerateReportRequest(string userName, string fromDate, string toDate)
        {
            UserName = userName;
            FromDate = fromDate;
            ToDate = toDate;
        }
    }
}

