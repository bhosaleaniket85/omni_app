using OmniApp.UI.Controllers;
using OmniApp.Domain.WhatsAppModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Common.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering; // Required for SelectListItem
using Dapper;
using OmniApp.Domain.WhatsAppModels.WAChatBotModel;
using static OmniApp.Domain.WhatsAppModels.WAChatBotModel.BotEnums;
using Newtonsoft.Json;
using OmniApp.Domain.Commons;
using EnumBotFlowAction = OmniApp.Domain.WhatsAppModels.WAChatBotModel.BotEnums.EnumBotFlowAction;
using OmniApp.Domain.OutboundModel.BotModels;
using OmniApp.Data.DBModels;
using OmniApp.Core.Utilities;
using System.Collections.Concurrent;
using OmniApp.Services.RepoServices;
using Microsoft.AspNetCore.Hosting;
using System.Configuration;
using Microsoft.Extensions.Configuration;
using OmniApp.Common;
using System.Text;



namespace OmniApp.UI.Areas.WAMessage.Controllers
{
    [Authorize]
    [Area("WAMessage")]
    [Route("[area]/[controller]/[action]")]
    public class WAChatBotFlowBuilderController(IWAChatBotNodeFlowService wAChatbotnodeFlowsService, IWAChatbotFlowsService wAChatBotService, IWorkContext workContext, IWebHostEnvironment webHostEnvironment, IConfiguration configuration) : BaseController
    {
        #region  chat bot flow View
        /// <summary>
        /// Author :  Maimun
        /// To create chat bot flow View of this Action result
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult Index(int? id)
        {
            int botId = 0;
            int.TryParse(id.ToString(), out botId);

            if (botId > 0)
            {
                // Get data using service
                var Chatflow = wAChatBotService.GetByIdAsync(botId).Result;

                ViewBag._flowdata = Chatflow?.FlowJsonData ?? "";
                ViewBag.BotName = Chatflow?.BotName ?? "";
            }
            else
            {
                ViewBag._flowdata = "";
                ViewBag.BotName = "";
            }

            return View();
        }

        #endregion  chat bot flow View

        #region Load ChatBotFlows 
        /// <summary>
        /// Author : Maimun
        /// Load ChatBotFlows  by ChatbotFlowId
        /// </summary>
        /// <param name="botId"></param>
        /// <returns></returns>

        [HttpGet]
        public async Task<IActionResult> GetChatBotFlow(int botId)
        {
            try
            {

                if (botId <= 0)
                    return BadRequest(new { error = "Invalid botId" });
                var userId = workContext.CurrentUser.UserId; // Use DI-based user context service

                var bot = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);

                if (bot == null)
                    return NotFound(new { error = "Bot not found" });

                return Ok(bot);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
        #endregion Load ChatBotFlows

        #region  Load Trigger Event
        /// <summary>
        /// Author : Maimun
        /// Load Trigger Event by Chatbotflow id
        /// </summary>
        /// <param name="botId"></param>
        /// <returns></returns>

        [HttpGet]
        public async Task<IActionResult> GetTriggerEventAction(int botId)
        {
            var userId = workContext.CurrentUser.UserId; // Use DI-based user context service
            var model = new WelcomeTriggerEventModel();

            var botFlow = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);
            if (botFlow != null)
            {
                model.TriggerKeywords = botFlow.TriggerKeywords;
                model.TriggerCondition = (EnumTriggerCondition)botFlow.TriggerCondition;
            }

            return PartialView("_EventTrigger", model);
        }
        #endregion  Load Trigger Event

        #region SaveTriggerEvent

        /// <summary>
        ///  Author : Maimun
        ///  insert and upadte trigger event in both table(WAChatBotNodeFlows, WAChatBotNodeFlows)
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>

        [HttpPost]
        public async Task<JsonResult> SaveTriggerEvent(IFormCollection form)
        {
            bool status = false;
            string message = "";

            try
            {
                string dynamicTriggerKeyword = form["DynamicTriggerKeyword"];
                string botIdStr = form["botid"];
                string keywordTriggerCondition = form["TriggerCondition"];
                string nodeId = form["NodeId"];

                if (string.IsNullOrEmpty(dynamicTriggerKeyword))
                    return Json(new { status = false, Message = "Keywords cannot be blank!" });

                int.TryParse(botIdStr, out int botId);
                int.TryParse(keywordTriggerCondition, out int triggerCondition);

                var keywordList = dynamicTriggerKeyword.Split("|", StringSplitOptions.RemoveEmptyEntries);
                string triggerKeyword = string.Join("|", keywordList);

                var botFlow = await wAChatBotService.GetByIdAsync(botId);
                if (botFlow != null)
                {
                    botFlow.TriggerKeywords = triggerKeyword;
                    botFlow.TriggerCondition = triggerCondition;
                    await wAChatBotService.UpdateAsync(botFlow);

                    var chatFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId);
                    if (chatFlow == null)
                    {
                        chatFlow = new WAChatBotNodeFlows
                        {
                            WAChatBotNodeFlowId = nodeId.Trim(),
                            NodeTital = "TriggerNode_" + botFlow.BotToken,
                            WAFlowChatBotId = botFlow.WAChatbotFlowId,
                            FlowType = "0",
                            Status = true,
                            UserId = workContext.CurrentUser.UserId,
                            LastModifiedOn = DateTime.Now,
                            ParentNodeId = "0_" + botFlow.BotToken,
                            VariableName = "",
                            VariableErrorMessage = "",
                            NodeData = triggerKeyword
                        };

                        await wAChatbotnodeFlowsService.AddAsync(chatFlow);
                    }
                    else
                    {
                        chatFlow.NodeData = triggerKeyword;
                        await wAChatbotnodeFlowsService.UpdateAsync(chatFlow);
                    }

                    status = true;
                    message = "Trigger keyword updated successfully!";
                }

                return Json(new { status = status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, Message = "Failed: " + ex.Message });
            }
        }
        #endregion SaveTriggerEvent

        #region UpdateFlowData
        /// <summary>
        ///  Author : Maimun
        ///  insert and upadte Flow Json data as html formate in WAChatBotNodeFlows
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        /// 
        [HttpPost]
        public async Task<JsonResult> UpdateFlowData(IFormCollection form)
        {
            bool status = false;
            string message = "";

            try
            {
                string flowData = form["_flowdata"];
                string botIdStr = form["botid"];

                if (!int.TryParse(botIdStr, out int botId))
                    return Json(new { status = false, Message = "Invalid bot ID" });

                int userId = workContext.CurrentUser.UserId;

                var botFlow = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);
                if (botFlow != null)
                {
                    botFlow.FlowJsonData = flowData;
                    await wAChatBotService.UpdateAsync(botFlow);

                    status = true;
                    message = "Flow data updated successfully.";
                }
                else
                {
                    message = "Bot flow not found.";
                }

                return Json(new { status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, Message = "Failed: " + ex.Message });
            }
        }

        #endregion UpdateFlowData

        #region GetVariableList
        /// <summary>
        /// Author : Maimun
        /// API endpoint to fetch variable list for a given FlowChatBotId.
        /// Steps:
        /// 1. Validate the FlowChatBotId from request.
        /// 2. Fetch variables from database using wAChatbotnodeFlowsService.
        /// 3. Map result into SelectListItem (Value = WAChatBotNodeFlowId, Text = VariableName).
        /// 4. Insert default variables (sender_number, wabaid, profilename).
        /// 5. Return JSON response with success flag, message, and variable list.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GetVariableList([FromBody] VariableListRequest request)
        {
            try
            {
                if (request?.FlowChatBotId <= 0)
                {
                    return BadRequest(new { success = false, message = "Invalid FlowChatBotId" });
                }

                // 1. Get your data
                var queryResult = await wAChatbotnodeFlowsService.GetVariablesByFlowChatBotIdAsync(request.FlowChatBotId);

                // 2. Properly convert and log the data
                var list = queryResult?
                    .Where(c => !string.IsNullOrWhiteSpace(c.VariableName))
                    .Select(c => new SelectListItem
                    {
                        Value = c.WAChatBotNodeFlowId.ToString(),
                        Text = c.VariableName
                    }).ToList() ?? new List<SelectListItem>();

                // 3. Add default items if needed
                var defaultItems = new List<SelectListItem>
        {
            new SelectListItem { Value = "0", Text = "sender_number" },
            new SelectListItem { Value = "0", Text = "wabaid" },
            new SelectListItem { Value = "0", Text = "profilename" }
        };

                list.InsertRange(0, defaultItems);

                // 4. PROPERLY LOG THE CONTENTS
                //Console.WriteLine("Variables to return:");
                //foreach (var item in list)
                //{
                //    Console.WriteLine($"- {item.Value}: {item.Text}");
                //}

                // 5. Return properly formatted response
                return Ok(new
                {
                    success = true,
                    message = "Variables loaded successfully",
                    data = list
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        #endregion GetVariableList

        #region Set All PartialView
        /// <summary>
        ///  Author : Maimun
        /// Returns the correct PartialView with model for a chatbot flow node 
        /// based on flowType, botId, and nodeId.
        /// </summary>
        [HttpGet]
        public ActionResult GetBotFlowPartialView(int flowType, int botId, string nodeId)
        {
            EnumBotFlowAction botFlowAction = (EnumBotFlowAction)flowType;
            dynamic obj = new WAChatBotNodeFlowsModel();
            string paritalView = "";
            WAChatbotFlows bot;
            WAChatBotNodeFlows chatFlow;
            bot = wAChatBotService.GetChatFlowsByFlowId(botId, workContext.CurrentUser.UserId).Result;
            if (bot == null)
            {
                return null;
            }
            switch (botFlowAction)
            {
                case EnumBotFlowAction.NA:
                    break;
                case EnumBotFlowAction.WhatsappTemplateMessage:
                    paritalView = "_BotWhatsappTemplateMessage";
                    obj = new BotWhatsappTemplateMessage();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {

                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotWhatsappTemplateMessage>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                    }
                    break;
                case EnumBotFlowAction.QuestionMessage:
                    paritalView = "_BotQuestionMessage";
                    obj = new BotQuestionMessageModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.AskQuestionOptionData = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotQuestionMessageModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.QuestionMessageData = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                        obj.WAFlowChatBotId = chatFlow.WAFlowChatBotId;
                    }
                    break;
                case EnumBotFlowAction.SentMessage:
                    paritalView = "_BotSendMessage";
                    obj = new BotSendMessageModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.IndexId = chatFlow.IndexId;
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.BotSendMessageData = "";
                    }
                    else
                    {
                        obj.IndexId = chatFlow.IndexId;
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.BotSendMessageData = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                        obj.WAFlowChatBotId = chatFlow.WAFlowChatBotId;
                    }
                    break;
                
                case EnumBotFlowAction.AskQuetion:
                    paritalView = "_BotAskQuestion";
                    obj = new BotAskQuestionModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.AskQuestionOptionData = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotAskQuestionModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.AskQuestionOptionData = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                    }
                    break;
                case EnumBotFlowAction.Webhook:
                    paritalView = "_BotWebhook";
                    obj = new BotWebhookModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.WebhookResponseCode = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotWebhookModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = string.IsNullOrEmpty(chatFlow.ParentNodeId) ? chatFlow.FromNodeId : chatFlow.ParentNodeId;
                        obj.WebhookResponseCodeData = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                    }
                    break;
                case EnumBotFlowAction.SetMultiList:
                    paritalView = "_BotSetMultiList";
                    obj = new BotMultiListModel();
                    chatFlow =  wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;

                    if (chatFlow == null)
                    {
                        // Creation mode
                        obj.WAFlowChatBotId = botId;
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.MultiListData = "{}"; // Initialize with empty JSON
                    }
                    else
                    {
                        // Edit mode - ensure all properties are properly set
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            try
                            {
                                obj = ConversionHelper.JsonToObject<BotMultiListModel>(chatFlow.NodeData);
                            }
                            catch
                            {
                                // If deserialization fails, initialize empty
                                obj = new BotMultiListModel();
                            }
                        }

                        // Ensure all properties are set even if NodeData was empty
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital ?? "";
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId ?? "";
                        obj.MultiListData = chatFlow.NodeData ?? "{}";
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                        obj.WAFlowChatBotId = chatFlow.WAFlowChatBotId;
                    }
                    break;
                case EnumBotFlowAction.CTAButton:
                    paritalView = "_CTAButton";
                    obj = new CTAButtonModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";
                        obj.CTAButtonData = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<CTAButtonModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.CTAButtonData = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                    }
                    break;
                case EnumBotFlowAction.ExportToGoogleSheet:
                    paritalView = "_BotExportToSheet";
                    obj = new MissedCallNodeModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.ParentNodeId = "";
                        obj.SpreadsheetId = "";
                        obj.SheetName = "";
                        obj.FlowType = (int)botFlowAction;
                        obj.BotExportData = "";
                        obj.SheetColumns = "";/*new List<string> { "A", "B", "C", "D", "E", "F" };*/


                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotGoogleSheetModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.BotExportDataOption = chatFlow.NodeData;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;

                    }
                    break;
                case EnumBotFlowAction.AgentNotification:
                    paritalView = "_BotAgentNotification";
                    obj = new BotAgentNotificationModel();
                    chatFlow = wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId).Result;
                    if (chatFlow == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        //obj.FlowType = (int)botFlowAction;
                        obj.ParentNodeId = "";


                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(chatFlow.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<BotAgentNotificationModel>(chatFlow.NodeData);
                        }
                        obj.NodeId = chatFlow.WAChatBotNodeFlowId;
                        obj.BotTitle = chatFlow.NodeTital;
                        obj.FlowType = chatFlow.FlowType;
                        obj.ParentNodeId = chatFlow.ParentNodeId;
                        obj.FromNodeId = chatFlow.FromNodeId;
                        obj.ToNodeId = chatFlow.ToNodeId;
                        obj.FromOptionId = chatFlow.FromOptionId;
                        obj.ToOptionId = chatFlow.ToOptionId;
                        obj.BotNotificationJson = JsonConvert.SerializeObject(obj.BotNotification);

                    }
                    break;
            }
            return PartialView(paritalView, obj);
        }

        #endregion Set All PartialView

        #region Create Connection
        /// <summary>
        ///  Author : Maimun
        /// Creates a connection (edge) between two chatbot flow nodes 
        /// by updating their relationship (fromNode → toNode, with option mapping).
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> CreateConnection(int botId, string fromNodeId, string toNodeId, string fromOptionId, string toOptionId)
        {
            bool status = false;
            try
            {
                int userId = workContext.CurrentUser.UserId;

                var bot = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);
                if (bot == null)
                {
                    return Json(new { status, message = "Failed: Invalid bot details, please reload the page." });
                }
                List<string> nodeIds = new List<string>();
                var chatFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(toNodeId);
                if (chatFlow != null)
                {
                    chatFlow.FromNodeId = fromNodeId;
                    chatFlow.ParentNodeId = fromNodeId;
                    chatFlow.ToNodeId = toNodeId;
                    chatFlow.FromOptionId = fromOptionId;
                    chatFlow.ToOptionId = toOptionId;

                    await wAChatbotnodeFlowsService.UpdateAsync(chatFlow);
                    status = true;
                }

                if (status)
                {
                    return Json(new { status = status, Message = "Success:" + string.Join(",", nodeIds) });
                }
                else
                {
                    return Json(new { status = status, Message = "Failed : Invalid bot details please reload the page." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { status = false, message = "Failed: " + ex.Message });
            }
        }
        #endregion Create Connection

        #region Create Node Connection 
        /// <summary>
        ///  Author : Maimun
        /// Creates or updates a chatbot flow node with its parent relationship 
        /// and flowType, then saves it to the database.
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> CreateConnectionNode(int botId, int flowType, string nodeId, string parentNodeId)
        {
            bool status = false;

            try
            {
                int userId = workContext.CurrentUser.UserId;
                var bot = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);

                if (bot == null)
                {
                    return Json(new { status, message = "Failed: Invalid bot details, please reload the page." });
                }

                EnumBotFlowAction botFlowAction = (EnumBotFlowAction)flowType;
                var chatFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(nodeId) ?? new WAChatBotNodeFlows();

                chatFlow.WAChatBotNodeFlowId = nodeId;
                chatFlow.NodeTital = chatFlow.NodeTital ?? string.Empty;
                chatFlow.WAFlowChatBotId = bot.WAChatbotFlowId;
                chatFlow.NodeData = chatFlow.NodeData ?? string.Empty;
                chatFlow.Status = true;
                chatFlow.UserId = userId;
                chatFlow.FlowType = string.IsNullOrEmpty(chatFlow.FlowType) ? ((int)botFlowAction).ToString() : chatFlow.FlowType;
                chatFlow.ParentNodeId = parentNodeId ?? string.Empty;
                chatFlow.LastModifiedOn = DateTime.UtcNow;

                await wAChatbotnodeFlowsService.AddAsync(chatFlow);
           
                status = true;

                return Json(new
                {
                    status,
                    message = status ? "Success" : "Failed: Unable to save the node."
                });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, message = "Failed: " + ex.Message });
            }
        }

        #endregion Create Node Connection 

        #region Save Send Message Node
        /// <summary>
        /// Author : Maimun
        /// Saves or updates a "Send Message" node in the chatbot flow.  
        /// Handles file uploads (image, audio, video, document),  
        /// preserves existing media if no new file is uploaded,  
        /// and stores processed message data into the database.
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> SaveSendMessageNodeData([FromForm] BotSendMessageModel model)
        {
            try
            {
                // Validate model
                if (model == null)
                {
                    return Json(new { status = false, Message = "Invalid request data" });
                }

                if (string.IsNullOrEmpty(model.NodeId))
                {
                    return Json(new { status = false, Message = "Node ID is required" });
                }

                // Get current user
                var user = workContext.CurrentUser;

                // Process uploaded files
                var uploadedFiles = new Dictionary<string, (IFormFile File, string MediaType)>();
                foreach (var file in Request.Form.Files)
                {
                    if (file.Length > 0)
                    {
                        var mediaType = GetMediaTypeFromFileName(file.FileName);
                        uploadedFiles.Add(file.Name, (file, mediaType));
                    }
                }

                // Deserialize message data
                var sendMessages = string.IsNullOrEmpty(model.BotSendMessageData)
                    ? new List<BotSendMessage>()
                    : JsonConvert.DeserializeObject<List<BotSendMessage>>(model.BotSendMessageData);

                // Get existing flow if available
                var existingFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(model.NodeId);
                var existingMessages = existingFlow != null && !string.IsNullOrEmpty(existingFlow.NodeData)
                    ? JsonConvert.DeserializeObject<List<BotSendMessage>>(existingFlow.NodeData)
                    : new List<BotSendMessage>();

                // Process each message
                foreach (var message in sendMessages)
                {
                    var fileKey = $"file_{message.Id}";
                    if (uploadedFiles.TryGetValue(fileKey, out var uploadedFile))
                    {
                        // Save new file and update message
                        var result = await MediaHelperService.SaveMediaFileAsync(
                            uploadedFile.File,
                            ChatMediaType.ChatBot,
                            user.UserName,
                            0,
                            webHostEnvironment,
                            configuration);

                        if (!result.Success)
                        {
                            return Json(new { status = false, Message = result.Message });
                        }

                        message.Link = result.LiveUrl;
                        message.FileName = result.FileName;
                        message.IsFilePresent = true;
                        message.Type = uploadedFile.MediaType;
                    }
                    else
                    {
                        // Preserve existing file if no new upload
                        var existingMessage = existingMessages.FirstOrDefault(x => x.Id == message.Id);
                        if (existingMessage != null && existingMessage.IsFilePresent)
                        {
                            message.Link = existingMessage.Link;
                            message.FileName = existingMessage.FileName;
                            message.IsFilePresent = true;
                            message.Type = existingMessage.Type;
                        }
                    }
                }

                // Update model with processed data
                model.BotSendMessageData = JsonConvert.SerializeObject(sendMessages);

                // Save to database
                if (existingFlow != null)
                {
                    // Update existing flow
                    existingFlow.NodeTital = model.BotTitle;
                    existingFlow.NodeData = model.BotSendMessageData;
                    existingFlow.LastModifiedOn = DateTime.Now;
                    existingFlow.ParentNodeId = model.ParentNodeId;

                    await wAChatbotnodeFlowsService.UpdateAsync(existingFlow);
                }
                else
                {
                    // Create new flow
                    var newFlow = new WAChatBotNodeFlows
                    {
                        WAChatBotNodeFlowId = model.NodeId,
                        NodeTital = model.BotTitle,
                        WAFlowChatBotId = model.WAFlowChatBotId,
                        FlowType = model.FlowType,
                        Status = true,
                        UserId = user.UserId,
                        LastModifiedOn = DateTime.Now,
                        ParentNodeId = model.ParentNodeId,
                        NodeData = model.BotSendMessageData
                    };

                    await wAChatbotnodeFlowsService.AddAsync(newFlow);
                }

                return Json(new
                {
                    status = true,
                    Message = "Message node saved successfully",
                    Data = model.BotSendMessageData
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    status = false,
                    Message = "An error occurred while saving: " + ex.Message
                });
            }
        }

        private string GetMediaTypeFromFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "text";

            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            return extension switch
            {
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" => "image",
                ".mp3" or ".wav" or ".ogg" or ".m4a" => "audio",
                ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm" => "video",
                ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or ".txt" => "document",
                _ => "file"
            };
        }

        #endregion Save Send Message Node

        #region Save Multilist Node

        [HttpPost]
        public async Task<IActionResult> SaveMultiListData([FromBody] BotMultiListModel formData)
        {
            try
            {
                if (formData == null)
                {
                    return BadRequest(new { success = false, Message = "Invalid data (null received)" });
                }

                int variableValidationType = 0;
                int.TryParse(formData.VariableValidationType, out variableValidationType);

                var chatFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(formData.NodeId);

                if (chatFlow == null)
                {
                    chatFlow = new WAChatBotNodeFlows
                    {
                        WAChatBotNodeFlowId = formData.NodeId,
                        NodeTital = formData.BotTitle ?? string.Empty,
                        WAFlowChatBotId = formData.WAFlowChatBotId,
                        FlowType = formData.FlowType,
                        Status = true,
                        UserId = workContext.CurrentUser.UserId,
                        LastModifiedOn = DateTime.Now,
                        ParentNodeId = formData.ParentNodeId,
                        VariableName = formData.VariableName,
                        VariableErrorMessage = formData.VariableErrorMessage,
                        VariableValidationType = variableValidationType,
                        NodeData = ConversionHelper.ObjectToJson(formData)
                    };

                    await wAChatbotnodeFlowsService.AddAsync(chatFlow);
                }
                else
                {
                    chatFlow.NodeTital = formData.BotTitle ?? string.Empty;
                    chatFlow.WAFlowChatBotId = formData.WAFlowChatBotId;
                    chatFlow.FlowType = formData.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = workContext.CurrentUser.UserId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = formData.ParentNodeId;
                    chatFlow.VariableName = formData.VariableName;
                    chatFlow.VariableErrorMessage = formData.VariableErrorMessage;
                    chatFlow.VariableValidationType = variableValidationType;
                    chatFlow.NodeData = ConversionHelper.ObjectToJson(formData);

                    await wAChatbotnodeFlowsService.UpdateAsync(chatFlow);
                }

                return Ok(new
                {
                    success = true,
                    Message = "MultiList saved successfully!",
                    Data = formData
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, Message = "Failed: " + ex.Message });
            }
        }


        #endregion Save Multilist Node

        #region Save Question Message Node

        [HttpPost]
        public async Task<IActionResult> SaveQuestionMessageData([FromBody] BotQuestionMessageModel formData)
        {
            try
            {
                if (formData == null)
                {
                    return BadRequest(new { success = false, Message = "Invalid data (null received)" });
                }

                int variableValidationType = 0;
                int.TryParse(formData.VariableValidationType, out variableValidationType);

                // Fetch node flow by NodeId
                var chatFlow = await wAChatbotnodeFlowsService.GetChatNodeFlowByNodeIdAsync(formData.NodeId);

                if (chatFlow == null)
                {
                    // Create new
                    chatFlow = new WAChatBotNodeFlows
                    {
                        WAChatBotNodeFlowId = formData.NodeId,
                        NodeTital = formData.BotTitle ?? string.Empty,
                        WAFlowChatBotId = formData.WAFlowChatBotId,
                        FlowType = formData.FlowType,
                        Status = true,
                        UserId = workContext.CurrentUser.UserId,
                        LastModifiedOn = DateTime.Now,
                        ParentNodeId = formData.ParentNodeId,
                        VariableName = formData.VariableName,
                        VariableErrorMessage = formData.VariableErrorMessage,
                        VariableValidationType = variableValidationType,
                        NodeData = ConversionHelper.ObjectToJson(formData)
                    };

                    await wAChatbotnodeFlowsService.AddAsync(chatFlow);
                }
                else
                {
                    // Update existing
                    chatFlow.NodeTital = formData.BotTitle ?? string.Empty;
                    chatFlow.WAFlowChatBotId = formData.WAFlowChatBotId;
                    chatFlow.FlowType =formData.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = workContext.CurrentUser.UserId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = formData.ParentNodeId;
                    chatFlow.VariableName = formData.VariableName;
                    chatFlow.VariableErrorMessage = formData.VariableErrorMessage;
                    chatFlow.VariableValidationType = variableValidationType;
                    chatFlow.NodeData = ConversionHelper.ObjectToJson(formData);

                    await wAChatbotnodeFlowsService.UpdateAsync(chatFlow);
                }

                return Ok(new
                {
                    success = true,
                    message = "QuestionMessage saved successfully!",
                    data = new
                    {
                        WAFlowChatBotId = formData.WAFlowChatBotId,
                        NodeId = formData.NodeId,
                        FlowType = formData.FlowType,
                        QuestionText = formData.QuestionText,
                        VariableName = formData.VariableName,
                        VariableValidationType = formData.VariableValidationType,
                        VariableErrorMessage = formData.VariableErrorMessage,
                        ParentNodeId = formData.ParentNodeId
                    }
                });

            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, Message = "Failed: " + ex.Message });
            }
        }

        #endregion Save Question Message Node


        #region DeleteNode
        /// <summary>
        /// Author : Maimun
        /// Delete Node by chatflow Id
        /// </summary>
        /// <param name="botId"></param>
        /// <param name="nodeId"></param>
        /// <returns></returns>

        [HttpGet]
        public async Task<JsonResult> DeleteNodeFlow(int botId, string nodeId)
        {
            bool status = false;
            try
            {
                int userId = workContext.CurrentUser.UserId;
                WAChatbotFlows bot = await wAChatBotService.GetChatFlowsByFlowId(botId, userId);

                if (bot == null)
                {
                    return Json(new { status = status, Message = "Failed : Invalid bot details, please reload the page." });
                }

                List<string> nodeIds = new List<string>();

                var chatFlowList = await wAChatbotnodeFlowsService.GetChatBotNodeFlowsTopToBottomByChatNodeFlowId(nodeId);
                if (chatFlowList != null && chatFlowList.Any())
                {
                    foreach (var item in chatFlowList.OrderByDescending(x => x.IndexId))
                    {
                        nodeIds.Add(item.WAChatBotNodeFlowId);
                        await wAChatbotnodeFlowsService.DeleteChatNodeFlowsbyNodeIdAsync(item.WAChatBotNodeFlowId, botId, userId);
                    }
                    status = true;
                }

                if (status)
                {
                    return Json(new { status = status, Message = "Success: " + string.Join(",", nodeIds) });
                }
                else
                {
                    return Json(new { status = status, Message = "Failed : No nodes found to delete." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.Message });
            }
        }

        #endregion



    }


}