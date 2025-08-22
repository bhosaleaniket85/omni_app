using Akka.Actor;
using OmniApp.Domain.SmsModels;
using OmniApp.Services.ExportService.CsvService;
using System.Globalization;
using System.IO.Compression;


namespace OmniApp.UI.Areas.SMS.Actors
{
    public class CsvExportActor : ReceiveActor
    {
        private readonly ICsvService _csvService;

        public CsvExportActor(ICsvService csvService)
        {
            _csvService = csvService;

            // Receives an ExportCsvRequest message and handles it with HandleExportCsv
            Receive<ExportCsvRequest>(message => Sender.Tell(HandleExportCsv(message)));
        }

        private string HandleExportCsv(ExportCsvRequest request)
        {
            int maxRowsPerFile = 700000;
            int numberOfFiles = (int)Math.Ceiling((double)request.ArchiveData.Count / maxRowsPerFile);

            using (var memoryStream = new MemoryStream())
            {
                using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    for (int i = 0; i < numberOfFiles; i++)
                    {
                        var batch = request.ArchiveData.Skip(i * maxRowsPerFile).Take(maxRowsPerFile).ToList();
                        if (batch.Any())
                        {
                            var csvBytes = _csvService.Write<SmsArchiveData>(batch);
                            var fromMonthName = request.FromDate.ToString("MMM", CultureInfo.InvariantCulture);
                            var toMonthName = request.ToDate.ToString("MMM", CultureInfo.InvariantCulture);
                            var fileName = $"ArchiveReport_{request.FromDate.Day}{fromMonthName}{request.FromDate.Year}to{request.ToDate.Day}{toMonthName}{request.ToDate.Year}_part{i + 1}.csv";

                            var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
                            using (var zipStream = zipEntry.Open())
                            {
                                zipStream.Write(csvBytes, 0, csvBytes.Length);
                            }
                        }
                    }
                }
                return Convert.ToBase64String(memoryStream.ToArray());
            }
        }
    }

    // Message to request CSV export
    public class ExportCsvRequest
    {
        public List<SmsArchiveData> ArchiveData { get; }
        public DateTime FromDate { get; }
        public DateTime ToDate { get; }

        public ExportCsvRequest(List<SmsArchiveData> archiveData, DateTime fromDate, DateTime toDate)
        {
            ArchiveData = archiveData;
            FromDate = fromDate;
            ToDate = toDate;
        }
    }
}
