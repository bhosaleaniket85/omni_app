using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.IO.Compression;
using System.Text;


namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class TTSCDRReportController(IHttpContextAccessor httpContextAccessor,IUsersService usersService, IVoiceUserSettingService voiceUserSettingService, IResellerService resellerService, ITTSTemplateService ttsTemplateService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            bool isValidUser = false;
            string message = string.Empty;
            var user = workContext.CurrentUser;
            var voiceUserSettings = await voiceUserSettingService.GetUserSettings(user.UserId);

            if (user != null && voiceUserSettings != null && voiceUserSettings.IsTTSUserEnabled)
            {
                Resellers reseller;
                string domainName = string.Empty;

                //reseller = await resellerService.GetReseller(user.ParentId);
                reseller = await resellerService.GetByIdAsync(user.ParentId);
                if (reseller != null)
                {
                    domainName = reseller.Domain;
                }
                else
                {
                    domainName = httpContextAccessor.HttpContext.Request.Host.Value;
                }

                string apiKey = user.APIKey;
                if (string.IsNullOrEmpty(user.APIKey))
                {
                    user.APIKey = Guid.NewGuid().ToString("N");
                    apiKey = user.APIKey;
                }

                TempData["APIKey"] = apiKey;

                //http://localhost:3558/api/TTSVoice/TTSVoiceCall?apikey=FxZO2WRW6U25YNULEBLaTD&templateId=1&f1=hi.wav&v1=Neha&f2=half.wav&v2=78&f3=hindi.wav&v3=85&f4=english.wav&v4=94&f5=history.wav&v5=95&f6=math.wav&v6=96&IsayD1=True&IsayD2=True&IsayD3=True&IsayD4=True&IsayD5=True&IsayD6=True&IsayD7=True&IsayD8=True&IsayD9=True&mobileNumber=7529963845
                TempData["API"] = $"{domainName}/api/TTSVoice/TTSVoiceCall?apikey={apiKey}&templateId=1&f1=hi.wav&v1=Neha&f2=half.wav&v2=78&f3=hindi.wav&v3=85&f4=english.wav&v4=94&f5=history.wav&v5=95&f6=math.wav&v6=96&number=8052128888&isdtmffile=0";
                //http://localhost:3558/api/TTSVoice/TTSCallReport?user=demo&password=demo&IsayD1=True&IsayD2=True&IsayD3=True&IsayD4=True&IsayD5=True&IsayD6=True&IsayD7=True&IsayD8=True&IsayD9=True&jobid=123           
                TempData["ttsCDRAPI"] = $"{domainName}/api/TTSVoice/TTSCallReport?apikey={apiKey}&jobid=123";
                TempData.Keep();

                isValidUser = voiceUserSettings.IsTTSUserEnabled;
            }

            if (!isValidUser)
            {
                message = "Error# Unauthorized access please contact the administrator.";
                ErrorNotification(message, true);
            }

            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from ViewVoiceTTSReport Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="mobileNumber"></param>
        /// <param name="callerId"></param>
        /// <param name="disposition"></param>
        /// <param name="fromDate"></param>
        /// <param name="toDate"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return CDRReport </returns>   
        [HttpGet]
        public virtual async Task<IActionResult> GetOTPOBDReport(int page = 1, int? rows = null, string mobileNumber = "", string callerId = "",string disposition = "", string fromDate = "", string toDate = "")
        {
            try
            {
                IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
                var user = workContext.CurrentUser;
              
                if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
                    searchKeyValue.Add("DateBetween", fromDate + "|" + toDate);
                if (!string.IsNullOrEmpty(mobileNumber))
                    searchKeyValue.Add("MobileNumber", mobileNumber);
                if (!string.IsNullOrEmpty(callerId))
                    searchKeyValue.Add("CallerId", callerId);
                if (!string.IsNullOrEmpty(disposition))
                    searchKeyValue.Add("Disposition", disposition);

                List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();              
                DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
                
                string where = "";
                if ((EnumUserRoles)user.RoleId == EnumUserRoles.Admin)
                {
                    where = "UserId != 0";
                }
                else if (((EnumUserRoles)user.RoleId == EnumUserRoles.Reseller) || ((EnumUserRoles)user.RoleId == EnumUserRoles.User))
                {
                    IEnumerable<int> userIds = await usersService.GetUserIdsByParentId(user.UserId);
                    string userIdsString = string.Join(", ", userIds); // Convert to comma-separated string
                    where = $"UserId IN ({userIdsString})";
                }
                else
                {
                    where = $"UserId = {user.UserId}";   // for agent
                }
                DataSourceResult result = await ttsTemplateService.GetTTSCDRReportListForGrid(request, where);

                //DataSourceResult result = await ttsTemplateService.GetTTSCDRReportListForGrid(request, user.UserId);
                ViewBag.TotalRows = result.Total;

                // Serialize the result data and store it in TempData for  Export method
                TempData["Report"] = JsonConvert.SerializeObject(result.Data);
                if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return PartialView("_IndexGrid", result.Data);
                }              
                //TempData["Report"] = result.Data;
                return PartialView("_IndexGrid", result.Data);
            }           
            catch (Exception ex)
            {
                ErrorNotification(ex.Message);
                return Redirect("Index");
            }         
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method downloads the CDR Report into a Zip file format
        /// </summary>     
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> ExportCDRReport()
        {
            try
            {
                var userName = workContext.CurrentUser.UserName;
                // Deserialize the data from TempData
                List<ViewVoiceTTSReport> ReportList = new List<ViewVoiceTTSReport>();
                if (TempData["Report"] != null)
                {
                    ReportList = JsonConvert.DeserializeObject<List<ViewVoiceTTSReport>>(TempData["Report"].ToString());
                } 

                if (ReportList != null && ReportList.Count > 0)
                {
                    // Create a CSV content
                    var csvContent = new StringBuilder();
                    csvContent.AppendLine("CallDate,Number,CallerId,Status,Duration,InputValue");

                    foreach (var item in ReportList)
                    {
                        csvContent.AppendLine($"{item.RequestDateTime},{item.MobileNumber},{item.CallerId},{item.Disposition},{item.Duration},{item.Userfield}");
                    }

                    // Create a memory stream for the CSV content
                    byte[] csvBytes = Encoding.UTF8.GetBytes(csvContent.ToString());
                    MemoryStream csvStream = new MemoryStream(csvBytes);

                    // Create a ZIP archive and add the CSV file to it
                    var zipStream = new MemoryStream();
                    using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        var entry = archive.CreateEntry($"{userName}_Report.csv");
                        using (var entryStream = entry.Open())
                        {
                            csvStream.Seek(0, SeekOrigin.Begin);
                            await csvStream.CopyToAsync(entryStream);
                        }
                    }
                    // Set the position of the zipStream to 0 before returning
                    zipStream.Seek(0, SeekOrigin.Begin);

                    // Return the ZIP archive as a file download
                    string fileName = "TTSCDRReport.zip";          
                    return File(zipStream, "application/zip", fileName, true);
                }
                else
                {
                    ErrorNotification("No data found.", true);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred while exporting the  file.", true);
                return RedirectToAction(nameof(Index));
            }

        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method opens new tab for APIDocument page
        /// </summary>     
        /// <returns></returns>
       
        //public ActionResult APIDocument()
        //{
        //    TempData.Keep();
        //    return View("APIDocument");
        //}
    }
}
