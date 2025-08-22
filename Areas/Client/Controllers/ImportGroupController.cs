using ExcelDataReader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.GroupContactModels;
using OmniApp.Domain.Mapper;
using OmniApp.Services.LoggerService;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;

namespace OmniApp.UI.Areas.Client.Controllers
{
    [Authorize]
    [Area("Client")]
    [Route("[area]/[controller]/[action]")]
    public class ImportGroupController(IGroupService groupService, IWorkContext workContext, IContactService contactService, INLogService nLogService) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<ActionResult> Index(string groupId = null)
        {
            try
            {
                var user = workContext.CurrentUser;
                int gid = Convert.ToInt32(groupId);
                ViewBag.SelectedGroupId = gid;
                if (gid > 0)
                {
                    var group = await groupService.GetByIdAsync(gid);
                    var contactList = await contactService.GetAllContactsByGroupId(group.GroupId);
                    if (contactList == null)
                    {
                        ErrorNotification("No contacts found for the group.", true);
                        return RedirectToAction("Index", "Groups", new { area = "Client" });
                    }
                    var groupByUserId = await groupService.GetGroupByUserIdAsync(user.UserId);
                    ViewBag.SelectedGroupName = groupByUserId;
                    return View();
                }
                else
                {
                    var groups = await groupService.GetGroupByUserIdAsync(user.UserId);
                    ViewBag.DisplyaAllGroupName = new SelectList(groups, "GroupId", "GroupName");
                    return View();
                }
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred." + ex, true);
                return View();
            }
        }

        /// <summary>
        /// Author :  Nisha
        /// This Method Add Contact
        /// </summary>
        /// <param name="contactViewModel"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddContact(ContactViewModel contactViewModel)
        {
            try
            {
                var user = workContext.CurrentUser;
                var groupId = Convert.ToInt32(Request.Form["HiddenGroupId"]);
                Contacts contacts = new Contacts
                {
                    UserId = user.UserId,
                    GroupId = groupId,
                    Name = contactViewModel.Name,
                    EmailId = contactViewModel.EmailId
                };
                if (contactViewModel.CellNumber != null)
                {
                    contacts.CellNumber = Utility.GetValidIndianFormatNumbers(contactViewModel.CellNumber);
                }
                else
                {
                    ErrorNotification("Please enter mobile number.", true);
                    return RedirectToAction("Index", contacts.GroupId);
                }
                if (contactViewModel.ContactId == 0)
                {
                    var contactList = await contactService.GetAllContactsByGroupId(contacts.GroupId);
                    var existingContact = contactList.FirstOrDefault(c => c.CellNumber == contacts.CellNumber);
                    if (existingContact != null)
                    {
                        WarningNotification("Number already exists in the group.", true);
                        return RedirectToAction("Index", contacts.GroupId);
                    }
                    else
                    {
                        await contactService.AddAsync(contacts);
                        nLogService.Info("Add contact by UserId " + user.UserId + " and contacts number is " + contacts.CellNumber, typeof(ImportGroupController));
                        var group = await groupService.UpdateCountByGroupId(contacts.GroupId, OperationEnum.Add, 1);
                        await groupService.UpdateAsync(group);
                        contactViewModel = MappingExtensions.MapTo<Contacts, ContactViewModel>(contacts);
                        SuccessNotification("Group Import Successfully.", true);
                    }
                    return RedirectToAction("Index", contacts.GroupId);
                }
                return RedirectToAction("Index", contacts.GroupId);
            }
            catch (Exception ex)
            {
                ErrorNotification("An error occurred while adding the contact to the group.", true);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Aamin 
        /// This Method gets the import file headers from excel or csv 
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> GetFileHeaders(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return Json(new { success = false, message = "No file uploaded" });

                if (!Utility.ValidateFileControls(file, out string message))
                    return Json(new { success = false, message = message });

                using var stream = file.OpenReadStream();
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                var headers = await ReadFileHeaders(stream, file.FileName);

                return headers.Count == 0
                    ? Json(new { success = false, message = "No headers found in the file." })
                    : Json(new { success = true, headers = headers });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error reading file: {ex.Message}. Please check the file format." });
            }
        }

        /// <summary>
        /// Author :  Kinjal 
        /// This Method Import contacts into contact Table and update in group Table
        /// </summary>
        /// <param name="file"></param>
        /// <param name="GroupId"></param>
        /// <returns></returns>
        public async Task<IActionResult> ImportContact(IFormFile file, int GroupId, int MobileColIndex, int NameColIndex, int EmailColIndex)
        {
            int userId = workContext.CurrentUser.UserId;

            try
            {
                if (!Utility.ValidateFileControls(file, out string message))
                {
                    ErrorNotification(message, true);
                    return RedirectToAction("Index");
                }

                using var stream = file.OpenReadStream();
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                var dataTable = await ReadFileData(stream, file.FileName);

                if (dataTable == null || dataTable.Rows.Count == 0)
                {
                    ErrorNotification("Uploaded file is empty or invalid.", true);
                    return RedirectToAction("Index");
                }

                var result = await ProcessContacts(dataTable, GroupId, userId, MobileColIndex, NameColIndex, EmailColIndex);

                if (result.success)
                {
                    SuccessNotification($"Successfully imported {result.count} contact(s).", true);
                }
                else
                {
                    ErrorNotification(result.message, true);
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ErrorNotification($"Error processing file: {ex.Message}. Please check the file format.", true);
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Author :  Aamin 
        /// It will gets the import file headers from excel
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        private async Task<List<string>> ReadFileHeaders(Stream stream, string fileName)
        {
            var extension = Path.GetExtension(fileName.ToLower());

            return extension switch
            {
                ".csv" => await ReadCsvHeaders(stream),
                ".xls" or ".xlsx" => ReadExcelHeaders(stream),
                _ => throw new NotSupportedException("Please select a CSV, XLS, or XLSX file.")
            };
        }

        private async Task<DataTable> ReadFileData(Stream stream, string fileName)
        {
            var extension = Path.GetExtension(fileName.ToLower());

            return extension switch
            {
                ".csv" => await ReadCsvData(stream),
                ".xls" or ".xlsx" => ReadExcelData(stream),
                _ => throw new NotSupportedException("Please select a CSV, XLS, or XLSX file.")
            };
        }
        /// <summary>
        /// Author :  Aamin 
        /// It will gets the import file headers from csv
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        private async Task<List<string>> ReadCsvHeaders(Stream stream)
        {
            var (encoding, delimiter, firstLine) = await DetectCsvFormat(stream);

            if (string.IsNullOrWhiteSpace(firstLine))
                return new List<string>();

            return firstLine.Split(delimiter.ToCharArray(), StringSplitOptions.None)
                           .Select(h => h.Trim().Trim('"').Trim())
                           .ToList();
        }

        /// <summary>
        /// Author :  Aamin 
        /// It will read csv data file
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        private async Task<DataTable> ReadCsvData(Stream stream)
        {
            var dataTable = new DataTable();
            var (encoding, delimiter, firstLine) = await DetectCsvFormat(stream);

            if (string.IsNullOrWhiteSpace(firstLine))
                return dataTable;

            // Create columns from header
            var headerColumns = firstLine.Split(delimiter.ToCharArray(), StringSplitOptions.None);
            foreach (var header in headerColumns)
            {
                dataTable.Columns.Add(header.Trim().Trim('"').Trim());
            }

            // Read data rows
            stream.Position = 0;
            using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            await reader.ReadLineAsync(); // Skip header

            string line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var values = line.Split(delimiter.ToCharArray(), StringSplitOptions.None);
                var row = dataTable.NewRow();

                for (int i = 0; i < Math.Min(values.Length, dataTable.Columns.Count); i++)
                {
                    row[i] = values[i].Trim().Trim('"').Trim();
                }

                dataTable.Rows.Add(row);
            }

            return dataTable;
        }

        private async Task<(Encoding encoding, string delimiter, string firstLine)> DetectCsvFormat(Stream stream)
        {
            var encodings = new[] { Encoding.UTF8, Encoding.GetEncoding("iso-8859-1"), Encoding.Default };
            var delimiters = new[] { ",", ";", "\t", "|" };

            foreach (var encoding in encodings)
            {
                try
                {
                    stream.Position = 0;
                    using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
                    var firstLine = await reader.ReadLineAsync();

                    if (string.IsNullOrWhiteSpace(firstLine)) continue;

                    // Find best delimiter
                    var bestDelimiter = ",";
                    var maxColumns = 1;

                    foreach (var delimiter in delimiters)
                    {
                        var columns = firstLine.Split(delimiter.ToCharArray(), StringSplitOptions.None);
                        if (columns.Length > maxColumns)
                        {
                            maxColumns = columns.Length;
                            bestDelimiter = delimiter;
                        }
                    }

                    return (encoding, bestDelimiter, firstLine);
                }
                catch
                {
                    continue;
                }
            }

            return (Encoding.UTF8, ",", "");
        }

        private List<string> ReadExcelHeaders(Stream stream)
        {
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var dsDataSet = reader.AsDataSet(new ExcelDataSetConfiguration()
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration() { UseHeaderRow = true }
            });

            return dsDataSet.Tables.Count > 0 && dsDataSet.Tables[0].Columns.Count > 0
                ? dsDataSet.Tables[0].Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList()
                : new List<string>();
        }

        private DataTable ReadExcelData(Stream stream)
        {
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var dsDataSet = reader.AsDataSet(new ExcelDataSetConfiguration()
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration() { UseHeaderRow = true }
            });

            return dsDataSet.Tables[0];
        }

        /// <summary>
        /// Author :  Aamin 
        /// This Method process  Import contacts into contact Table and update in group Table
        /// </summary>
        /// <param name="dataTable"></param>
        /// <param name="GroupId"></param>
        /// <param name="userId"></param>
        /// <param name="EmailColIndex"></param>
        /// <param name="MobileColIndex"></param>
        /// <param name="NameColIndex"></param>
        /// <returns></returns>
        private async Task<(bool success, int count, string message)> ProcessContacts(DataTable dataTable, int GroupId, int userId, int MobileColIndex, int NameColIndex, int EmailColIndex)
        {
            // Get existing contacts in normalized format
            var existingContacts = (await contactService.GetContactsByGroupIdOrUserIdAsync(GroupId, userId))
                .Select(c => Utility.GetValidIndianFormatNumbers(c))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToHashSet();

            var processedNumbers = new HashSet<string>();
            var (finalNumbers, finalEmails, finalNames) = (new List<string>(), new List<string>(), new List<string>());

            foreach (DataRow row in dataTable.Rows)
            {
                if (row.ItemArray.All(item => item == null || string.IsNullOrWhiteSpace(item.ToString())))
                    continue;

                var rawNumber = GetColumnValue(row, MobileColIndex);
                if (string.IsNullOrWhiteSpace(rawNumber) || !Utility.IsWholeNumber(rawNumber))
                    continue;

                var validNumber = Utility.GetValidIndianFormatNumbers(rawNumber);
                if (string.IsNullOrWhiteSpace(validNumber) ||
                    existingContacts.Contains(validNumber) ||
                    processedNumbers.Contains(validNumber))
                    continue;

                processedNumbers.Add(validNumber);
                finalNumbers.Add(validNumber);
                finalEmails.Add(GetColumnValue(row, EmailColIndex));
                finalNames.Add(GetColumnValue(row, NameColIndex));
            }

            if (!finalNumbers.Any())
                return (false, 0, "Invalid data or new mobile numbers found to import.");

            var success = await contactService.ImportContactsToGroup(finalNumbers, finalEmails, finalNames, GroupId, userId);

            if (success)
            {
                nLogService.Info($"Imported contacts by UserId {userId}: {string.Join(",", finalNumbers)}", typeof(ImportGroupController));
                await UpdateGroupContactCount(GroupId);
                return (true, finalNumbers.Count, "");
            }

            return (false, 0, "An error occurred while importing contacts.");
        }

        private string GetColumnValue(DataRow row, int colIndex) =>
            colIndex >= 0 && colIndex < row.ItemArray.Length
                ? row[colIndex]?.ToString().Trim() ?? ""
                : "";

        private async Task UpdateGroupContactCount(int groupId)
        {
            var contacts = await contactService.GetAllContactsByGroupId(groupId);
            var group = await groupService.GetByIdAsync(groupId);
            group.TotalContacts = contacts.Count;
            await groupService.UpdateAsync(group);
        }
        //[HttpPost]
        //public async Task<IActionResult> ImportContact(IFormFile file, int GroupId)
        //{
        //    int userId = workContext.CurrentUser.UserId;
        //    var existingContactList = await contactService.GetContactsByGroupIdOrUserIdAsync(GroupId, userId);
        //    DataTable dataTable = null;
        //    try
        //    {
        //        string message = string.Empty;
        //        if (Utility.ValidateFileControls(file, out message))
        //        {
        //            List<string> numberList = new List<string>();
        //            List<string> emailIdList = new List<string>();
        //            List<string> nameList = new List<string>();
        //            using (Stream stream = file.OpenReadStream())
        //            {
        //                IExcelDataReader reader = null;
        //                if (file.FileName.ToLower().EndsWith(".xls"))
        //                {
        //                    reader = ExcelReaderFactory.CreateBinaryReader(stream);
        //                }
        //                else if (file.FileName.ToLower().EndsWith(".xlsx"))
        //                {
        //                    reader = ExcelReaderFactory.CreateOpenXmlReader(stream);
        //                    if (reader == null)
        //                    {
        //                        ErrorNotification("Unable to initialize file reader", true);
        //                        return Redirect("Index");
        //                    }
        //                    // reader.IsFirstRowAsColumnNames = true;
        //                    DataSet result = reader.AsDataSet();
        //                    dataTable = result.Tables[0];
        //                    reader.Close();
        //                }
        //                else if (file.FileName.ToLower().EndsWith(".csv"))
        //                {
        //                    dataTable = ReadFilesDataToDataTable(stream);
        //                }
        //                foreach (DataRow dr in dataTable.Rows)
        //                {
        //                    string[] columns = dr[0].ToString().Split('\t');
        //                    string number = columns[0].ToString().Trim();
        //                    if (Utility.IsWholeNumber(number))
        //                    {
        //                        numberList.Add(number);
        //                    }
        //                    else
        //                    {
        //                        ErrorNotification("Please enter valid number.", true);
        //                        return RedirectToAction("Index");
        //                    }
        //                    if (dr.Table.Columns.Count >= 1)
        //                        emailIdList.Add(dr[1].ToString().Trim());
        //                    nameList.Add(dr[2].ToString().Trim());
        //                }
        //                List<string> duplicateNumbers;
        //                numberList = numberList.Select(c => Utility.GetValidIndianFormatNumbers(c)).Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        //                emailIdList = emailIdList.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        //                nameList = nameList.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        //                //duplicateNumbers = numberList.Intersect(existingContactList.Select(c => c.CellNumber)).ToList();
        //                duplicateNumbers = numberList.Intersect(existingContactList).ToList();
        //                if (duplicateNumbers.Any())
        //                {
        //                    WarningNotification("Mobile Number already exists in the group!", true);
        //                    return RedirectToAction("Index");
        //                }
        //                var checkStatus = await contactService.ImportContactsToGroup(numberList, emailIdList, nameList, GroupId, userId);
        //                if (checkStatus == true)
        //                {
        //                    nLogService.Info("Import contacts by UserId " + userId + " and Contacts are " + numberList, typeof(ImportGroupController));
        //                    var listOfContacts = await contactService.GetAllContactsByGroupId(GroupId);
        //                    var listOfGroups = await groupService.GetByIdAsync(GroupId);
        //                    listOfGroups.TotalContacts = listOfContacts.Count;
        //                    await groupService.UpdateAsync(listOfGroups);
        //                    SuccessNotification("Contacts imported successfully.", true);
        //                }
        //                else
        //                {
        //                    ErrorNotification("An error occurred while importing contacts.", true);
        //                }
        //                return Redirect("Index");
        //            }
        //        }
        //        else
        //        {
        //            ErrorNotification(message, true);
        //            return RedirectToAction("Index");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        ErrorNotification("Please check the selected file. There is some formatting issue.", true);
        //    }
        //    return RedirectToAction("Index");
        //}

    }
}