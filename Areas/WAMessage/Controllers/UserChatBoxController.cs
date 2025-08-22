using System.Data;
using System.Drawing.Printing;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Newtonsoft.Json;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Mvc.Filters;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.WhatsAppModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using Org.BouncyCastle.Asn1.Ocsp;
using static System.Web.Razor.Parser.SyntaxConstants;

namespace OmniApp.UI.Areas.WAMessage.Controllers
{
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    [ProductAccess(EnumProducts.WhatsApp)]
    public class UserChatBoxController(IWorkContext workContext, IWABAChannelService channelService, IWAUserChatBoxService wAUserChatBoxService, IUsersService usersService, IWAAgentService wAAgentService,
        IWATemplateService wATemplateService) : BaseController
    {
        #region Index View
        /// <summary>
        /// Author: Nisha  
        ///  This Method will be Used for getting User cahts on page load  
        /// </summary>
        /// <returns>Returns the view with User chats</returns>
        public IActionResult Index()
        {
            return View();
        }
        #endregion

        /// <summary>
        /// Author: Nisha  
        /// Retrieves Channels details for the log-in user.
        /// </summary>
        /// <returns>List of Channels</returns>
        [HttpGet]
        public async Task<IActionResult> GetChannels()
        {
            int userId = workContext.CurrentUser.UserId;
            var channels = await channelService.GetActiveChannelsByUserId(userId);
            return Json(channels);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves chat count statistics for the current user based on channel and chat type.
        /// </summary>
        /// <param name="channel">The WhatsApp channel number (WABANumber)</param>
        /// <param name="chatType">The type of chat filter (UnRead, UnAssigned, Assigned, Replied, archive)</param>
        /// <returns>Chat count summary including unread, assigned, and replied chat counts</returns>
        [HttpPost]
        public async Task<IActionResult> GetChatCount(string channel, string chatType)
        {
            var user = workContext.CurrentUser;
            if (user == null)
            {
                return Ok(new { AllCount = 0, UnAssingnedCount = 0, AssignedCount = 0, UnReadChatCount = 0, RepliedChatCount = 0 });
            }

            int userId = user.UserId;
            bool isArchive = chatType == "archive";
            string fromDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            string toDate = DateTime.Now.ToString("yyyy-MM-dd");

            string whereCondition = $"UserId = {userId} AND (IsDeleted = 0 OR IsDeleted IS NULL)";
            if (!isArchive)
            {
                whereCondition += $" AND ((ReceivedDate BETWEEN '{fromDate} 00:00:00.000' AND '{toDate} 23:59:59.999'))";
            }
            if (!string.IsNullOrWhiteSpace(channel) && channel != "All")
            {
                whereCondition += $" AND WABANumber = '{channel}'";
            }
            if (!string.IsNullOrWhiteSpace(chatType))
            {
                whereCondition += chatType switch
                {
                    "UnRead" => " AND DeliveryStatus = 'Sent' AND ChatType = 'IN'",
                    "UnAssigned" => " AND AgentId = 0 ",
                    "Assigned" => " AND AgentId != 0 ",
                    "Replied" => $" AND AgentId = {userId} AND ChatType = 'OUT'",
                    _ => ""
                };
            }
            var chatCounts = await wAUserChatBoxService.GetChatHistoryCount(isArchive, whereCondition, userId);
            var result = chatCounts.FirstOrDefault() ?? new ChatCountRequestModel();

            return Ok(result);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves a paginated list of WhatsApp chat messages for the currently logged-in user, 
        /// Supports filtering by channel, chat type (e.g., UnRead, Assigned, Replied), and search text.
        /// Groups chats by sender-receiver pair and includes agent assignment info.
        /// Also checks for the 24-hour window restriction for outgoing messages.
        /// </summary>
        /// <param name="channel">The selected channel number. "All" means no filtering.</param>
        /// <param name="chatType">The chat type filter (e.g., UnRead, Assigned, Replied, etc.).</param>
        /// <param name="request">SearchRequest object with optional search term.</param>
        /// <param name="pageIndex">Current page number for pagination.</param>
        /// <param name="pageSize">Number of items per page.</param>
        /// <returns>JSON result with paginated, grouped chat history and agent assignment info.</returns>
        [HttpPost]
        public async Task<IActionResult> GetChatList(string channel, string chatType, [FromBody] SearchRequest request, int pageIndex = 1, int pageSize = 50)
        {
            var user = workContext.CurrentUser;
            if (user == null)
            {
                return Ok(new { totalPages = 0, currentPage = 1, isOnline = false, allChats = new List<WebChatsModel>() });
            }
            int userId = user.UserId;

            // Check 24-hour window for sending free-form messages
            #region Check if 24 hours passed by last time message received
            var lastMessageReceived = await wAUserChatBoxService.GetLastChatMessageReceivedBySender(userId);
            if (lastMessageReceived != null)
            {
                DateTime responseTime = lastMessageReceived.ReceivedDate == null ? DateTime.MinValue : (DateTime)lastMessageReceived.ReceivedDate;

                var dateTimNow = DateTime.Now;
                var diff = dateTimNow.Subtract(responseTime);
                if (diff.TotalHours > 24)
                {
                    this.ErrorNotification("Failed:24 hour window is closed. Window is calculated from the time your customer last messaged you. Beyond the 24hours, you can only send template messages to the customer. The 24hour window will open up again ONLY once the customer responds to you. Till the customer responds, you can only send template messages.");
                    return Ok(new
                    {
                        isOnline = user.IsOnline,
                        allChats = new List<WebChatsModel>(),
                        //error = "24-hour window is closed. You can only send template messages until the customer replies."
                    });
                }
            }
            #endregion

            bool isOnline = user.IsOnline;
            bool isArchive = chatType.ToLower() == "archive";
            string fromDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            string toDate = DateTime.Now.ToString("yyyy-MM-dd");

            string whereCondition = $"UserId = {userId} AND (IsDeleted = 0 OR IsDeleted IS NULL)";
            if (!isArchive)
            {
                whereCondition += $" AND ((ReceivedDate BETWEEN '{fromDate} 00:00:00.000' AND '{toDate} 23:59:59.999'))";
            }
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                whereCondition += $" AND (wa_id LIKE '%{request.Search}%' OR ProfileName LIKE '%{request.Search}%')";
            }
            if (!string.IsNullOrWhiteSpace(channel) && channel != "All")
            {
                whereCondition += $" AND WABANumber = '{channel}'";
            }
            if (!string.IsNullOrWhiteSpace(chatType))
            {
                whereCondition += chatType switch
                {
                    "UnRead" => " AND DeliveryStatus = 'Sent' AND ChatType = 'IN'",
                    "UnAssigned" => " AND AgentId = 0 ",
                    "Assigned" => " AND AgentId != 0 ",
                    "Replied" => $" AND AgentId = {userId} AND ChatType = 'OUT'",
                    _ => ""
                };
            }

            var (chatList, totalRecords) = await wAUserChatBoxService.GetChatHistory(isArchive, whereCondition, userId, pageIndex, pageSize);

            // Step 1: Get distinct AgentIds (ignoring 0/default)
            var agentIds = chatList
                .Select(x => x.AgentId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            // Step 2: Get agent names (assumes method like GetAgentNamesByIdsAsync exists)
            Dictionary<int, string> agentNameMap = new(); // fallback if empty
            if (agentIds.Any())
            {
                agentNameMap = await wAAgentService.GetAgentNamesByUserIdsAsync(agentIds);
            }

            // Group, Map, Prepare Response
            var groupedChats = chatList
                .GroupBy(c =>
                {
                    var pair = new[] { c.FromNumber, c.ToNumber };
                    Array.Sort(pair);
                    return string.Join("-", pair);
                })
                .Select(g =>
                {
                    var chats = g.OrderByDescending(c => c.ReceivedDate).ToList();
                    var lastChat = chats.First();
                    var agentId = lastChat.AgentId;

                    return new WebChatsModel
                    {
                        Chats = chats.Select(x => new ChatModel
                        {
                            WAInboxId = x.WAInboxId,
                            MessageId = x.MessageId,
                            MessageText = x.MessageText,
                            MessageType = x.MessageType,
                            ReceivedDate = x.ReceivedDate,
                            ChatType = x.ChatType,
                            DeliveryStatus = x.DeliveryStatus,
                        }).ToList(),
                        SenderNumber = lastChat.ToNumber,
                        ProfileName = lastChat.ProfileName,
                        LastUserMessage = lastChat.MessageText,
                        LastMessageOn = lastChat.ReceivedDate.ToString("yyyy-MM-dd HH:mm:ss"),
                        TimePassed = (DateTime.Now - lastChat.ReceivedDate).TotalMinutes < 60
                              ? $"{(DateTime.Now - lastChat.ReceivedDate).Minutes} min ago"
                              : lastChat.ReceivedDate.ToString("hh:mm tt"),
                        WAInboxId = lastChat.WAInboxId,
                        AssignedTo = agentNameMap.ContainsKey(agentId) ? agentNameMap[agentId] : "",
                        UnReadCount = chats.Count(x => x.ChatType == "IN" && x.DeliveryStatus == "Sent"),
                    };
                }).ToList();

            var model = new
            {
                isOnline = isOnline,
                allChats = groupedChats,
            };

            var jsonResult = JsonConvert.SerializeObject(model);
            return Ok(jsonResult);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves a filtered and grouped list of WhatsApp chat messages for the currently logged-in user.
        /// Supports filtering by channel, chat type (e.g., UnRead, Assigned, Replied), and search term.
        /// Groups chats by sender-receiver pair and includes agent assignment information.
        /// Also checks if the 24-hour messaging window has expired for the user's last received message.
        /// </summary>
        /// <param name="channel">Channel filter for chat listing. Pass "All" to include all channels.</param>
        /// <param name="chatType">Chat type filter (e.g., UnRead, Assigned, Replied, Archive).</param>
        /// <param name="request">Request object containing search term and paging options.</param>
        /// <returns>
        /// A JSON result containing:
        /// - Grouped chat list with message details
        /// - Assignment status
        /// - Various chat counts (e.g., unread, assigned, replied)
        /// - Online status of the user
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> GetListOfChatsold(string channel, string chatType, [FromBody] SearchRequest request)
        {
            List<WebChatsModel> webChatModel = new List<WebChatsModel>();
            var user = workContext.CurrentUser;
            if (user == null)
            {
                return Ok(new { totalPages = 0, currentPage = 1, isOnline = false, allChats = new List<WebChatsModel>() });
            }
            int userId = user.UserId;

            ///Check if 24 hours passed 
            #region Check if 24 hours passed by last time message received
            var lastMessageReceived = await wAUserChatBoxService.GetLastChatMessageReceivedBySender(userId);
            if (lastMessageReceived != null)
            {
                DateTime responseTime = lastMessageReceived.ReceivedDate == null ? DateTime.MinValue : (DateTime)lastMessageReceived.ReceivedDate;
                var dateTimNow = DateTime.Now;
                var diff = dateTimNow.Subtract(responseTime);
                if (diff.TotalHours > 24)
                {
                    this.ErrorNotification("Failed:24 hour window is closed. Window is calculated from the time your customer last messaged you. Beyond the 24hours, you can only send template messages to the customer. The 24hour window will open up again ONLY once the customer responds to you. Till the customer responds, you can only send template messages.");
                    //return "Failed:24 hour window is closed. Window is calculated from the time your customer last messaged you. Beyond the 24hours, you can only send template messages to the customer. The 24hour window will open up again ONLY once the customer responds to you. Till the customer responds, you can only send template messages.";
                }
            }
            #endregion

            bool isOnline = user.IsOnline;
            bool isArchive = false;
            string fromDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
            string toDate = DateTime.Now.ToString("yyyy-MM-dd");
            string whereCondition = $"UserId = {userId} AND (IsDeleted = 0 OR IsDeleted IS NULL)";
            if (chatType == "archive")
            {
                isArchive = true;
            }
            else
            {
                whereCondition += $" AND ((ReceivedDate BETWEEN '{fromDate} 00:00:00.000' AND '{toDate} 23:59:59.999'))";
            }
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                whereCondition += $" AND (wa_id LIKE '%{request.Search}%' OR ProfileName LIKE '%{request.Search}%')";
            }
            if (!string.IsNullOrWhiteSpace(channel) && channel != "All")
            {
                whereCondition += $" AND WABANumber = '{channel}'";
            }
            // Additional filters
            if (!string.IsNullOrWhiteSpace(chatType))
            {
                whereCondition += chatType switch
                {
                    "UnRead" => " AND DeliveryStatus = 'Sent' AND ChatType = 'IN'",
                    "UnAssigned" => " AND AgentId = 0 AND ChatType = 'IN'",
                    "Assigned" => " AND AgentId != 0 AND ChatType = 'IN'",
                    "Replied" => $" AND AgentId = {userId} AND ChatType = 'OUT'",
                    _ => ""
                };
            }
            var chatHistoryCount = await wAUserChatBoxService.GetChatHistoryCount(isArchive, whereCondition, userId);


            var (chatList, totalRecords) = await wAUserChatBoxService.GetChatHistory(isArchive, whereCondition, userId, 1, 50);

            // Step 1: Get distinct AgentIds (ignoring 0/default)
            var agentIds = chatList
                .Select(x => x.AgentId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            // Step 2: Get agent names (assumes method like GetAgentNamesByIdsAsync exists)
            Dictionary<int, string> agentNameMap = new(); // fallback if empty
            if (agentIds.Any())
            {
                agentNameMap = await wAAgentService.GetAgentNamesByUserIdsAsync(agentIds);
                // Example return: List<AgentModel> { AgentId, AgentName }
                //agentNameMap = agents.ToDictionary(a => a.AgentId, a => a.AgentName);
            }

            if (chatList.Count <= 0)
            {
                webChatModel.Add(new WebChatsModel
                {
                    Chats = new List<ChatModel>(),
                    UnReadCount = 0,
                    LastMessageOn = DateTime.Now.ToString(),
                    ProfileName = "",
                    SenderNumber = "",
                    TimePassed = "",
                    WAInboxId = 0,
                    LastUserMessage = "",
                    AssignedTo = "", // <-- add this to WebChatsModel
                    AllCount = chatHistoryCount.FirstOrDefault().AllCount,
                    UnAssingnedCount = chatHistoryCount.FirstOrDefault().UnAssignedCount,
                    AssignedCount = chatHistoryCount.FirstOrDefault().AssignedCount,
                    UnChatReadCount = chatHistoryCount.FirstOrDefault().UnReadChatCount,
                    RepliedCount = chatHistoryCount.FirstOrDefault().RepliedChatCount
                });
            }
            else
            {
                var groupedChats = chatList
                   //.GroupBy(c => c.wa_id)
                   .GroupBy(c =>
                   {
                       var pair = new[] { c.FromNumber, c.ToNumber };
                       Array.Sort(pair);
                       return string.Join("-", pair); // e.g., "919714507109-919909042939"
                   })
                  .Select(g =>
                  {
                      var chats = g.OrderByDescending(c => c.ReceivedDate).ToList();
                      var lastChat = chats.First();
                      var agentId = lastChat.AgentId;

                      return new WebChatsModel
                      {
                          Chats = chats.Select(x => new ChatModel
                          {
                              WAInboxId = x.WAInboxId,
                              MessageId = x.MessageId,
                              MessageText = x.MessageText,
                              MessageType = x.MessageType,
                              ReceivedDate = x.ReceivedDate,
                              ChatType = x.ChatType,
                              DeliveryStatus = x.DeliveryStatus,
                              // Add more fields as needed
                          }).ToList(),
                          SenderNumber = lastChat.ToNumber,
                          ProfileName = lastChat.ProfileName,
                          LastUserMessage = lastChat.MessageText,
                          LastMessageOn = lastChat.ReceivedDate.ToString("yyyy-MM-dd HH:mm:ss"),
                          TimePassed = (DateTime.Now - lastChat.ReceivedDate).TotalMinutes < 60
                                ? $"{(DateTime.Now - lastChat.ReceivedDate).Minutes} min ago"
                                : lastChat.ReceivedDate.ToString("hh:mm tt"),
                          WAInboxId = lastChat.WAInboxId,
                          AssignedTo = agentNameMap.ContainsKey(agentId) ? agentNameMap[agentId] : "",
                          UnReadCount = chats.Count(x => x.ChatType == "IN" && x.DeliveryStatus == "Sent"),
                          AllCount = chatHistoryCount.FirstOrDefault().AllCount,
                          UnAssingnedCount = chatHistoryCount.FirstOrDefault().UnAssignedCount,
                          AssignedCount = chatHistoryCount.FirstOrDefault().AssignedCount,
                          UnChatReadCount = chatHistoryCount.FirstOrDefault().UnReadChatCount,
                          RepliedCount = chatHistoryCount.FirstOrDefault().RepliedChatCount
                      };
                  }).ToList();
                webChatModel.AddRange(groupedChats);
            }
            var model = new
            {
                isOnline = isOnline,
                allChats = webChatModel,
            };

            var jsonResult = JsonConvert.SerializeObject(model);
            return Ok(jsonResult);
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves chat messages for a specific WhatsApp sender number associated with the current user.
        /// Applies optional filters for archived status and limits results to messages received within the last 24 hours (for non-archive).
        /// Supports role-based filtering if the user is an Agent (includes parent user’s messages).
        /// </summary>
        /// <param name="senderNumber">The WhatsApp number (wa_id) of the sender to retrieve messages for.</param>
        /// <param name="page">The current page number for pagination (default is 1).</param>
        /// <param name="pageSize">The number of messages to retrieve per page (default is 50).</param>
        /// <returns>
        /// Returns a JSON result containing:
        /// - List of messages (sorted by WAInboxId ascending)
        /// - Total record count
        /// - Current page and page size info
        /// </returns>
        /// <response code="200">Returns the list of chat messages with pagination metadata.</response>
        /// <response code="500">Returns if an internal server error occurs.</response>
        [HttpGet]
        public async Task<IActionResult> GetUserChatMessages(string senderNumber, int page = 1, int pageSize = 50)
        {
            //string chatId = jsonData.GetProperty("beforeChatId").GetString();
            try
            {
                var user = workContext.CurrentUser;

                //bool isArchive = chatType == "archive";
                bool isArchive = false; // or determine from query param
                string whereCondition = $"UserId = {user.UserId} AND wa_id = '{senderNumber}' AND (IsDeleted = 0 OR IsDeleted IS NULL)";

                if (isArchive)
                {
                    //if (!string.IsNullOrWhiteSpace(chatId))
                    //{
                    //    whereCondition += $" AND WAInboxId < {chatId}";
                    //}
                }
                else
                {
                    string fromDate = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                    string toDate = DateTime.Now.ToString("yyyy-MM-dd");

                    whereCondition += $@" AND ((ReceivedDate BETWEEN '{fromDate} 00:00:00.000' AND '{toDate} 23:59:59.999'))";
                }

                if (user.RoleId == (int)EnumUserRoles.Agent)
                {
                    var getUser = await usersService.GetByIdAsync(user.UserId);
                    if (getUser != null)
                    {
                        whereCondition = $"UserId IN ({user.UserId}, {getUser.ParentId}) AND wa_id = '{senderNumber}'";
                    }
                }

                int maxChat = 1000;
                var (chatList, totalRecords) = await wAUserChatBoxService.GetChatHistory(isArchive, whereCondition, user.UserId, 1, 50);

                var messages = chatList?.OrderBy(r => r.WAInboxId).Take(maxChat).ToList();

                //return Ok(messages);
                return Ok(new
                {
                    messages,
                    totalRecords,
                    currentPage = page,
                    pageSize
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error :" + ex);
            }
        }

        /// <summary>
        /// Author: Nisha  
        /// Retrieves a list of available agents mapped to the currently logged-in user.
        /// </summary>
        /// <returns>
        /// Returns a JSON array of agents with their ID and Name.
        /// </returns>
        /// <response code="200">Returns the list of available agents for the user.</response>
        [HttpGet]
        public async Task<IActionResult> GetAgentsForUser()
        {
            int userId = workContext.CurrentUser.UserId;
            var agents = await wAAgentService.GetAvailableAgentsByUserId(userId);
            var result = agents.Select(a => new { id = a.WAAgentId, name = a.AgentName }).ToList();
            return Json(result);
        }

        /// <summary>
        /// Author: Nisha  
        /// Assigns a specific WhatsApp chat to a selected agent for the current user.
        /// </summary>
        /// <param name="agentId">The ID of the agent to whom the chat is being assigned.</param>
        /// <param name="number">The WhatsApp number (wa_id) of the user/chat to be assigned.</param>
        /// <returns>
        /// Returns a JSON result indicating success and the ID of the new agent mapping record,
        /// or an error message if assignment fails.
        /// </returns>
        /// <response code="200">Returns success with mapping ID if assignment succeeds.</response>
        /// <response code="500">Returns failure with exception message if assignment fails.</response>
        [HttpPost]
        public async Task<IActionResult> AssignChatToAgent(int agentId, string number)
        {
            try
            {
                int userId = workContext.CurrentUser.UserId;
                DateTime createdDate = DateTime.Now;
                var model = new WAAgentMapping
                {
                    AgentId = agentId,
                    UserId = userId,
                    wa_id = number,
                    CreatedDate = createdDate
                };
                long id = await wAAgentService.AssignAgentChatByAgentId(model);

                return Json(new { success = true, data = id });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        /// <summary>
        /// Author: Nisha  
        /// Retrieves all active WhatsApp message templates for the currently logged-in user.
        /// </summary>
        /// <returns>
        /// A JSON list of active templates specific to the current user.
        /// </returns>
        /// <response code="200">Returns list of templates.</response>
        [HttpGet]
        public async Task<IActionResult> GetTemplatesForUser()
        {
            int userId = workContext.CurrentUser.UserId;
            var model = await wATemplateService.GetAllActiveAsync(userId);
            return Json(model);
        }

    }
    // Request Model to Parse JSON
    public class SearchRequest
    {
        public string Search { get; set; }
    }

}
