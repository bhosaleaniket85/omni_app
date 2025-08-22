using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Domain.OutboundModel.BotModels;
using OmniApp.Common.Infrastructure;
using OmniApp.Core.Utilities;
using OmniApp.Data.DBModels;
using OmniApp.Data.Services;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using System.Data;
using System.Drawing.Imaging;
using TagLib.Mpeg4;
using static TagLib.Mpeg4.AppleDataBox;

namespace OmniApp.UI.Areas.Voice.Controllers
{
    [Authorize]
    [Area("Voice")]
    [Route("[area]/[controller]/[action]")]
    public class FlowBuilderController(ICampaignFlowService campaignFlowService, ICampaignNodeFlowService campaignNodeFlowService, IWorkContext workContext, IDbService dbService, IWebHostEnvironment webHostEnvironment, IAsteriskServerService asteriskServerService, IVoiceUserSettingService voiceUserSettingService, IResourceFilesService resourceFilesService) : BaseController
    {
        /// <summary>
        /// Author : Roshni
        /// Store User Uploaded Media File in TempSoundFiles Directory
        /// </summary>
        private string StorageRoot
        {
            get { return Path.Combine(webHostEnvironment.WebRootPath, "TempSoundFiles"); }
        }

        /// <summary>
        /// Author :  Roshni
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public IActionResult Index(int? id)
        {
            // var id = Request["id"].ToString();
            int botId = 0;
            int.TryParse(id.ToString(), out botId);
            if (id > 0)
            {
                var voiceflow = campaignFlowService.GetByIdAsync(botId).Result;
                ViewBag._flowdata = voiceflow == null ? "" : voiceflow.FlowData;
                ViewBag.CampaignName = voiceflow.CampaignFlowName == null ? "" : voiceflow.CampaignFlowName;
            }
            return View();
        }

        #region GetFlowData and Get FlowData
        /// <summary>
        /// Author : Roshni
        /// Load VoiceCampaignFlows  by VoiceCampaignFlowId
        /// </summary>
        /// <param name="botId"></param>
        /// <returns></returns>
        public async Task<IActionResult> GetChatBotFlow(int botId)
        {
            try
            {
                return await Task.Run(() =>
                {
                    CampaignsFlow bot;
                    bot = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, workContext.CurrentUser.UserId).Result;
                    return Ok(bot);
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.ToString() });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Get and Load PartialView by FlowActionType
        /// </summary>
        /// <param name="flowType"></param>
        /// <param name="botId"></param>
        /// <param name="nodeId"></param>
        /// <returns></returns>
        [HttpGet]
        public ActionResult GetBotFlowPartialView(int flowType, int botId, string nodeId)
        {
            EnumBotFlowAction botFlowAction = (EnumBotFlowAction)flowType;
            dynamic obj = new AudioFileNodeModel();
            string paritalView = "";
            CampaignsFlow bot;
            CampaignNodeFlows campaignNode;
            bot = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, workContext.CurrentUser.UserId).Result;
            if (bot == null)
            {
                return null;
            }
            switch (botFlowAction)
            {
                case EnumBotFlowAction.NA:
                    break;
                case EnumBotFlowAction.AudioFile:
                    paritalView = "_AudioFile";
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.SoundFileName = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.SoundFileName = campaignNode.NodeData;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                    }
                    break;
                case EnumBotFlowAction.AudioFileWithGatherDTMF:
                    paritalView = "_AudioFileWithGatherDTMF";
                    obj = new FileWithGatherDtmfNodeModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.GatherDtmfOptionData = "";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(campaignNode.NodeData))
                        {
                            obj = ConversionHelper.JsonToObject<FileWithGatherDtmfNodeModel>(campaignNode.NodeData);
                        }
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.GatherDtmfOptionData = campaignNode.NodeData;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.SoundFileName = campaignNode.SoundFileName;
                        obj.WrongInputSoundFileName = campaignNode.WrongInputSoundFileName;
                        obj.ErrorSoundFileName = campaignNode.ErrorSoundFileName;
                        obj.RetryDelay = campaignNode.RetryDelay;
                        obj.RetryAttempt = campaignNode.RetryAttempt;
                    }
                    break;
                case EnumBotFlowAction.AudioFileWithDynamicDTMF:
                    paritalView = "_AudioFileWithDynamicDTMF";
                    obj = new FileWithDynamicDtmfNodeModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.NoOfInputsToCapture = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.NoOfInputsToCapture = campaignNode.NodeData;
                        obj.WaitTimeOut = campaignNode.WaitTimeOut;
                        obj.SoundFileName = campaignNode.SoundFileName;
                    }
                    break;
                case EnumBotFlowAction.AgentTransfer:
                    paritalView = "_AgentTransfer";
                    obj = new AgentTransferNodeModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.AgentNumbers = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.AgentNumbers = campaignNode.NodeData;
                        obj.CallMode = campaignNode.CallMode;
                        obj.SoundFileName = campaignNode.SoundFileName;
                        obj.WrongInputSoundFileName = campaignNode.WrongInputSoundFileName;
                        obj.ErrorSoundFileName = campaignNode.ErrorSoundFileName;
                        obj.RetryDelay = campaignNode.RetryDelay;
                        obj.RetryAttempt = campaignNode.RetryAttempt;
                        obj.IsCallRecordingEnabled = campaignNode.IsCallRecordingEnabled;
                        obj.IsStickyAgentEnabled = campaignNode.IsStickyAgentEnabled;
                    }
                    break;
                case EnumBotFlowAction.Webhook:
                    paritalView = "_WebHookUrl";
                    obj = new WebHookUrlModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.CallBackUrl = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.CallBackUrl = campaignNode.NodeData;
                    }
                    break;
                case EnumBotFlowAction.TimeValidation:
                    paritalView = "_TimeValidation";
                    obj = new TimeValidationModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.DayTimeOptionData = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.DayTimeOptionData = campaignNode.NodeData;
                    }
                    break;
                case EnumBotFlowAction.AutoReply:
                    paritalView = "_AutoReply";
                    obj = new AutoReplyModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.NotificationsData = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.NotificationsData = campaignNode.NodeData;
                    }
                    break;
                case EnumBotFlowAction.MissedCall:
                    paritalView = "_MissedCall";
                    obj = new MissedCallNodeModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.MissCallOptionsData = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.SoundFileName = campaignNode.SoundFileName;
                        obj.MissCallOptionsData = campaignNode.NodeData;
                    }
                    break;
                case EnumBotFlowAction.VoiceRecording:
                    paritalView = "_VoiceRecording";
                    obj = new VoiceRecoringNodeModel();
                    campaignNode = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                    if (campaignNode == null)
                    {
                        obj.NodeId = nodeId;
                        obj.BotTitle = "";
                        obj.FlowType = botFlowAction.ToString();
                        obj.ParentNodeId = "";
                        obj.WaitTimeOut = "";
                    }
                    else
                    {
                        obj.IndexId = campaignNode.IndexId;
                        obj.NodeId = campaignNode.ChatBotNodeFlowId;
                        obj.BotTitle = campaignNode.NodeTitle;
                        obj.FlowType = campaignNode.FlowType;
                        obj.ParentNodeId = campaignNode.ParentNodeId;
                        obj.FromNodeId = campaignNode.FromNodeId;
                        obj.ToNodeId = campaignNode.ToNodeId;
                        obj.FromOptionId = campaignNode.FromOptionId;
                        obj.ToOptionId = campaignNode.ToOptionId;
                        obj.WaitTimeOut = campaignNode.WaitTimeOut;
                        obj.SoundFileName = campaignNode.SoundFileName;
                    }
                    break;
            }
            return PartialView(paritalView, obj);
        }
        #endregion

        #region Create Connection 
        /// <summary>
        /// Author : Roshni
        /// Create Connection Node when Node ia added
        /// </summary>
        /// <param name="botId"></param>
        /// <param name="flowType"></param>
        /// <param name="nodeId"></param>
        /// <param name="parentNodeId"></param>
        /// <returns></returns>
        public JsonResult CreateConnectionNode(int botId, int flowType, string nodeId, string parentNodeId)
        {
            bool status = false;
            CampaignsFlow bot;
            bot = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, workContext.CurrentUser.UserId).Result;
            if (bot == null)
            {
                return Json(new { status = status, Message = "Failed : Invalid bot details please reload the page." });
            }
            //if (!campaignNodeFlowService.IsChildNodeExistByParentNodeAsync(parentNodeId, botId).Result)
            {
                EnumBotFlowAction botFlowAction = (EnumBotFlowAction)flowType;
                CampaignNodeFlows chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId).Result;
                if (chatFlow == null)
                {
                    chatFlow = new CampaignNodeFlows();
                }
                chatFlow.ChatBotNodeFlowId = nodeId;
                chatFlow.NodeTitle = string.IsNullOrEmpty(chatFlow.NodeTitle) ? "" : chatFlow.NodeTitle;
                chatFlow.FlowChatBotId = bot.CampaignFlowId;
                chatFlow.NodeData = string.IsNullOrEmpty(chatFlow.NodeData) ? "" : chatFlow.NodeData;
                chatFlow.Status = true;
                chatFlow.UserId = workContext.CurrentUser.UserId;
                chatFlow.FlowType = string.IsNullOrEmpty(chatFlow.FlowType) ? flowType.ToString() : chatFlow.FlowType;
                //chatFlow.FlowType = string.IsNullOrEmpty(chatFlow.FlowType) ? botFlowAction.ToString() : chatFlow.FlowType;
                //chatFlow.ParentNodeId = string.IsNullOrEmpty(chatFlow.ParentNodeId) ? "" : parentNodeId;
                chatFlow.ParentNodeId = string.IsNullOrEmpty(parentNodeId) ? "" : parentNodeId;
                chatFlow.LastModifiedOn = DateTime.Now;
                campaignNodeFlowService.AddAsync(chatFlow);
                status = true;
            }
            if (status)
            {
                return Json(new { status = status, Message = "Success" });
            }
            else
            {
                return Json(new { status = status, Message = "Failed : Invalid bot details please reload the page." });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Create Connection for CampaignFlows During Node is Added
        /// </summary>
        /// <param name="botId"></param>
        /// <param name="fromNodeId"></param>
        /// <param name="toNodeId"></param>
        /// <param name="fromOptionId"></param>
        /// <param name="toOptionId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<JsonResult> CreateConnection(int botId, string fromNodeId, string toNodeId, string fromOptionId, string toOptionId)
        {
            bool status = false;
            try
            {
                CampaignsFlow bot;
                bot = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, workContext.CurrentUser.UserId).Result;
                if (bot == null)
                {
                    return Json(new { Message = "Failed : Invalid bot details please reload the page." });
                }
                List<string> nodeIds = new List<string>();
                var chatFlowList = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(toNodeId).Result;
                if (chatFlowList != null)
                {
                    chatFlowList.FromNodeId = fromNodeId;
                    chatFlowList.ToNodeId = toNodeId;
                    chatFlowList.FromOptionId = fromOptionId;
                    chatFlowList.ToOptionId = toOptionId;
                    await campaignNodeFlowService.UpdateAsync(chatFlowList);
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
                return Json(new { Message = "Failed : " + ex.ToString() });
            }
        }
        [HttpGet]
        public async Task<JsonResult> CheckIsValidChildNode(string nodeId, int botId, string flowType)
        {
            try
            {
                // Retrieve parent node details asynchronously
                var parentNodeDetails = await campaignNodeFlowService.ParentNodeDetailsAsync(nodeId, botId);

                // If parent node details are not found, return true status
                if (parentNodeDetails == null)
                {
                    return Json(new { status = true });
                }

                // Parse FlowType to EnumBotFlowAction
                if (!Enum.TryParse(parentNodeDetails.FlowType, out EnumBotFlowAction parentFlowType))
                {
                    // Log parsing error if necessary
                    // logger.LogError("Invalid FlowType value: {FlowType}", parentNodeDetails.FlowType);

                    // Default to true if FlowType is not recognized
                    //return Json(new { status = true });
                }

                // Parse flowType parameter to EnumBotFlowAction
                if (!Enum.TryParse(flowType, out EnumBotFlowAction childFlowType))
                {
                    // Log parsing error if necessary
                    // logger.LogError("Invalid flowType value: {FlowType}", flowType);

                    // Default to true if flowType is not recognized
                    //return Json(new { status = true });
                }

                // Define invalid child flow types based on parent flow type
                var invalidChildFlowTypes = new HashSet<EnumBotFlowAction>();

                switch (parentFlowType)
                {
                    case EnumBotFlowAction.AudioFileWithDynamicDTMF:
                        invalidChildFlowTypes = new HashSet<EnumBotFlowAction>
                {
                    EnumBotFlowAction.AudioFile,
                    EnumBotFlowAction.AudioFileWithDynamicDTMF,
                    EnumBotFlowAction.AudioFileWithGatherDTMF,
                    EnumBotFlowAction.VoiceRecording,
                    EnumBotFlowAction.MissedCall,
                    EnumBotFlowAction.AgentTransfer,
                    EnumBotFlowAction.TimeValidation
                };
                        break;

                    case EnumBotFlowAction.AudioFileWithGatherDTMF:
                        return Json(new { status = true });

                    case EnumBotFlowAction.AutoReply:
                        invalidChildFlowTypes = new HashSet<EnumBotFlowAction>
                {
                    EnumBotFlowAction.AudioFile,
                    EnumBotFlowAction.AudioFileWithDynamicDTMF,
                    EnumBotFlowAction.AudioFileWithGatherDTMF,
                    EnumBotFlowAction.VoiceRecording,
                    EnumBotFlowAction.MissedCall,
                    EnumBotFlowAction.AgentTransfer,
                    EnumBotFlowAction.TimeValidation
                };
                        break;

                    case EnumBotFlowAction.MissedCall:
                        invalidChildFlowTypes = new HashSet<EnumBotFlowAction>
                {
                    EnumBotFlowAction.AudioFile,
                    EnumBotFlowAction.AgentTransfer,
                    EnumBotFlowAction.VoiceRecording,
                    EnumBotFlowAction.AudioFileWithGatherDTMF,
                    EnumBotFlowAction.AudioFileWithDynamicDTMF,
                    EnumBotFlowAction.TimeValidation
                };
                        break;

                    case EnumBotFlowAction.VoiceRecording:
                        invalidChildFlowTypes = new HashSet<EnumBotFlowAction>
                {
                    EnumBotFlowAction.AudioFile,
                    EnumBotFlowAction.AudioFileWithDynamicDTMF,
                    EnumBotFlowAction.AudioFileWithGatherDTMF,
                    EnumBotFlowAction.VoiceRecording,
                    EnumBotFlowAction.MissedCall,
                    EnumBotFlowAction.AgentTransfer
                };
                        break;

                    case EnumBotFlowAction.AgentTransfer:
                        invalidChildFlowTypes = new HashSet<EnumBotFlowAction>
                {
                    EnumBotFlowAction.AudioFile,
                    EnumBotFlowAction.AudioFileWithDynamicDTMF,
                    EnumBotFlowAction.AudioFileWithGatherDTMF,
                    EnumBotFlowAction.VoiceRecording,
                    EnumBotFlowAction.MissedCall
                };
                        break;
                }

                // Check if the child flow type is in the set of invalid types
                if (invalidChildFlowTypes.Contains(childFlowType))
                {
                    return Json(new { status = false, message = "Please select valid Flow Type." });
                }

                // Await the asynchronous call to check if the child node exists
                var nodeDetail = await campaignNodeFlowService.IsChildNodeExistByParentNodeAsync(nodeId, botId);
                bool status = nodeDetail != null ? nodeDetail.Status : true;
                return Json(new { status = status, message = "You Add only one child node from the parentnode." });
            }
            catch (Exception ex)
            {
                // Log the exception for diagnostics
                // logger.LogError(ex, "Error checking if child node exists");

                // Return false status in case of an exception
                return Json(new { status = false });
            }
        }

        #endregion

        #region Save TriggerEvent
        [HttpPost]
        public async Task<JsonResult> SaveTriggerEvent(int botId, string nodeId)
        {
            try
            {
                // Check if botId is valid
                if (botId <= 0)
                {
                    return Json(new { status = false, Message = "Invalid bot ID" });
                }

                // Fetch campaign flow asynchronously
                var campaignFlow = await campaignFlowService.GetByIdAsync(botId);
                if (campaignFlow == null)
                {
                    return Json(new { status = false, Message = "Campaign flow not found" });
                }

                // Fetch campaign node flow by nodeId asynchronously
                var campaignNodeFlow = await campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(nodeId);
                if (campaignNodeFlow == null)
                {
                    // Create a new CampaignNodeFlow if not found
                    campaignNodeFlow = new CampaignNodeFlows
                    {
                        ChatBotNodeFlowId = nodeId.Trim(),
                        NodeTitle = "TriggerNode_" + campaignFlow.CampaignToken,
                        FlowChatBotId = campaignFlow.CampaignFlowId,
                        FlowType = "0",
                        Status = true,
                        UserId = workContext.CurrentUser.UserId,
                        LastModifiedOn = DateTime.Now,
                        ParentNodeId = "0_" + campaignFlow.CampaignToken,
                        NodeData = ""
                    };

                    // Add the new node flow
                    await campaignNodeFlowService.AddAsync(campaignNodeFlow);

                    return Json(new { status = true, Message = "Success" });
                }
                else
                {
                    return Json(new { status = false, Message = "Node already exists" });
                }
            }
            catch (Exception ex)
            {
                // Log the exception if needed
                return Json(new { status = false, Message = "Failed: " + ex.Message });
            }
        }

        #endregion

        #region AudioFile
        /// <summary>
        /// Author : Roshni
        /// Get All SoundFileResource by UserId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public JsonResult GetSoundFileResourceList()
        {
            List<SoundFileResource> soundFiles = new List<SoundFileResource>();
            int userId = workContext.CurrentUser.UserId;
            string userName = workContext.CurrentUser.UserName;
            soundFiles = dbService.GetAll<SoundFileResource>("SELECT * FROM SoundFileResource WHERE UserId=@UserId ORDER BY SoundFileResourcesId DESC", new { UserId = userId }).Result.ToList();
            var list = (from c in soundFiles
                        select new
                        {
                            Value = c.SoundFileResourcesId.ToString(),
                            Text = c.SoundFileName,
                            Url = "/TempSoundFiles/" + userName + "/" + c.AliasName
                        }).ToList();
            return Json(list);
        }
        /// <summary>
        /// Author : Roshni
        /// Upload Sound File to SoundFileResource table
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public string UploadFile()
        {
            string message = string.Empty;
            var file = Request.Form.Files[0];
            try
            {
                string pathForSaving = Path.Combine(StorageRoot, workContext.CurrentUser.UserName);
                var fileExtension = Path.GetExtension(file.FileName);
                string nameOfFile = Path.GetFileNameWithoutExtension(file.FileName);

                var userId = workContext.CurrentUser.UserId;
                string FileName = $"{userId}_{nameOfFile}_{Guid.NewGuid()}{fileExtension}";

                if (!Directory.Exists(pathForSaving))
                {
                    Directory.CreateDirectory(pathForSaving);
                }
                var filePath = Path.Combine(pathForSaving, FileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyToAsync(stream);
                }

                if (!resourceFilesService.IsSoundFileExistsAsync(file.FileName).Result)
                {
                    int audioDuration = SoundInfo.AudioDuration(filePath);
                    var voiceUserSetttings = voiceUserSettingService.GetByIdAsync(userId).Result;
                    bool isFileApproval = voiceUserSetttings.IsFileApprovalRights;

                    var objSoundFileResource = new SoundFileResource
                    {
                        AliasName = FileName,
                        UserId = userId,
                        SoundFileName = nameOfFile,
                        UploadDateTime = DateTime.Now,
                        TotalSeconds = audioDuration,
                        Status = isFileApproval ? (int)EnumFileStatus.Approve : (int)EnumFileStatus.Pending,
                    };
                    resourceFilesService.AddAsync(objSoundFileResource);
                    message = "File Uploaded Successfully.";
                    //message = asteriskServerService.UploadSoundFile(pathForSaving).Result;

                    //if (message.StartsWith("Success"))
                    //{
                    //    SuccessNotification("File Uploaded Successfully.", true);
                    //}
                    //else
                    //{
                    //    ErrorNotification(message, true);
                    //}
                }
                else
                {
                    message = "Sound File already exists!";
                }
            }
            catch (Exception ex)
            {
                message = ex.ToString();
            }
            return message;
        }
        /// <summary>
        /// Author : Roshni
        /// Save AudioFile Node
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveAudioFileNodeData([FromBody] AudioFileNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.SoundFileName;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "AudioFile Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.SoundFileName;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "AudioFile Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message, Data = model.SoundFileName });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region FileWithGatherDtmf
        /// <summary>
        /// Author : Roshni
        /// Save AudioFile Node
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveGatherDtmfNodeData([FromBody] FileWithGatherDtmfNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = ConversionHelper.ObjectToJson(model);
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WrongInputSoundFileName = model.WrongInputSoundFileName;
                    chatFlow.ErrorSoundFileName = model.ErrorSoundFileName;
                    chatFlow.RetryAttempt = model.RetryAttempt;
                    chatFlow.RetryDelay = model.RetryDelay;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "Gather Dtmf Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = ConversionHelper.ObjectToJson(model);
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WrongInputSoundFileName = model.WrongInputSoundFileName;
                    chatFlow.ErrorSoundFileName = model.ErrorSoundFileName;
                    chatFlow.RetryAttempt = model.RetryAttempt;
                    chatFlow.RetryDelay = model.RetryDelay;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "Gather Dtmf Node added successfully!";
                }
                status = true;
                message = ConversionHelper.ObjectToJson(model);
                return Json(new { status = status, Message = message, Data = model.SoundFileName });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region FileWithDynamicDtmf
        /// <summary>
        /// Author : Roshni
        /// Save DynamicDtmf Node
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveDynamicDtmfNodeData([FromBody] FileWithDynamicDtmfNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.NodeData = model.NoOfInputsToCapture;
                    chatFlow.WaitTimeOut = model.WaitTimeOut;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "DynamicDtmf Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.NodeData = model.NoOfInputsToCapture;
                    chatFlow.WaitTimeOut = model.WaitTimeOut;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "DynamicDtmf Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message, Data = model.SoundFileName });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region AgentTransfer
        /// <summary>
        /// Author : Roshni
        /// Get All Agents by UserId
        /// </summary>
        /// <returns></returns>
        public JsonResult GetAgentsList()
        {
            List<VoiceAgents> agents = new List<VoiceAgents>();
            int userId = workContext.CurrentUser.UserId;
            using (var _db = dbService.GetVoiceConnection())
            {
                agents = _db.QueryAsync<VoiceAgents>("SELECT * FROM voiceagents WHERE UserId=@UserId ", new { UserId = userId }).Result.ToList();
            }
            var list = from c in agents
                       select new
                       {
                           c.AgentId,
                           c.MobileNumber,
                           AgentName = c.AgentName + " (" + c.MobileNumber + ")"
                       };
            return Json(list);
        }

        /// <summary>
        /// Author : Roshni
        /// Save AgentTransfer Node
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveAgentTransferNodeData([FromBody] AgentTransferNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.AgentNumbers;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WrongInputSoundFileName = model.WrongInputSoundFileName;
                    chatFlow.ErrorSoundFileName = model.ErrorSoundFileName;
                    chatFlow.CallMode = model.CallMode;
                    chatFlow.RetryAttempt = model.RetryAttempt;
                    chatFlow.RetryDelay = model.RetryDelay;
                    chatFlow.IsCallRecordingEnabled = model.IsCallRecordingEnabled;
                    chatFlow.IsStickyAgentEnabled = model.IsStickyAgentEnabled;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "AgentTransfer Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.AgentNumbers;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WrongInputSoundFileName = model.WrongInputSoundFileName;
                    chatFlow.ErrorSoundFileName = model.ErrorSoundFileName;
                    chatFlow.CallMode = model.CallMode;
                    chatFlow.RetryAttempt = model.RetryAttempt;
                    chatFlow.RetryDelay = model.RetryDelay;
                    chatFlow.IsCallRecordingEnabled = model.IsCallRecordingEnabled;
                    chatFlow.IsStickyAgentEnabled = model.IsStickyAgentEnabled;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "AgentTransfer Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message, Data = model.SoundFileName });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region WebHookUrl
        /// <summary>
        /// Author : Roshni
        /// Save WebHookUrl Node
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveWebHookUrlNodeData([FromBody] WebHookUrlModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.CallBackUrl;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "WebHookUrl Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.CallBackUrl;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "WebHookUrl Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region TimeValidation
        /// <summary>
        /// Author : Roshni
        /// Save TimeValidation Node
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveTimeValidationNodeData([FromBody] TimeValidationModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.DayTimeOptionData;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "TimeValidation Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.DayTimeOptionData;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "TimeValidation Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region AutoReply
        /// <summary>
        /// Author : Roshni
        /// Save AutoReply Node
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        ///  [HttpPost]
        public JsonResult SaveAutoReplyNodeData([FromBody] AutoReplyModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.NotificationsData;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "AutoReply Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.NodeData = model.NotificationsData;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "AutoReply Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region MissedCall
        /// <summary>
        /// Author : Roshni
        /// Save MissedCall Node
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveMissedCallNodeData([FromBody] MissedCallNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.NodeData = model.MissCallOptionsData;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "MissedCall Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.NodeData = model.MissCallOptionsData;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "MissedCall Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        /// <summary>
        /// Author : Roshni
        /// Get All OBD Flow by UserId
        /// </summary>
        /// <returns></returns>
        [HttpPost]
        public JsonResult GetObdFlowListOnly()
        {
            List<CampaignsFlow> flows = new List<CampaignsFlow>();
            int userId = workContext.CurrentUser.UserId;
            flows = dbService.GetAll<CampaignsFlow>("SELECT * FROM CampaignsFlow WHERE UserId=@UserId and Status=1 and CampaignFlowType=1", new { UserId = userId }).Result.ToList();
            var list = (from c in flows
                        select new SelectListItem
                        {
                            Value = c.CampaignFlowId.ToString(),
                            Text = c.CampaignFlowName
                        }).ToList();

            return Json(list);
        }
        #endregion

        #region VoiceRecording
        /// <summary>
        /// Author : Roshni
        /// Save DynamicDtmf Node
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult SaveVoiceRecordingNodeData([FromBody] VoiceRecoringNodeModel model)
        {
            bool status = false;
            string message = "";
            try
            {
                int userId = workContext.CurrentUser.UserId;
                var chatFlow = campaignNodeFlowService.GetCampaignNodeFlowByNodeIdAsync(model.NodeId).Result;
                if (chatFlow != null)
                {
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WaitTimeOut = model.WaitTimeOut;
                    campaignNodeFlowService.UpdateAsync(chatFlow);
                    message = "VoiceRecording Node updated successfully!";
                }
                else
                {
                    chatFlow = new CampaignNodeFlows();
                    chatFlow.ChatBotNodeFlowId = model.NodeId;
                    chatFlow.NodeTitle = string.IsNullOrEmpty(model.BotTitle) ? "" : model.BotTitle;
                    chatFlow.FlowChatBotId = model.FlowChatBotId;
                    chatFlow.FlowType = model.FlowType;
                    chatFlow.Status = true;
                    chatFlow.UserId = userId;
                    chatFlow.LastModifiedOn = DateTime.Now;
                    chatFlow.ParentNodeId = model.ParentNodeId;
                    chatFlow.SoundFileName = model.SoundFileName;
                    chatFlow.WaitTimeOut = model.WaitTimeOut;
                    campaignNodeFlowService.AddAsync(chatFlow);
                    message = "VoiceRecording Node added successfully!";
                }
                status = true;
                return Json(new { status = status, Message = message, Data = model.SoundFileName });
            }
            catch (Exception ex)
            {
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion

        #region UpdateFlowData
        /// <summary>
        /// Author : Roshni
        /// Update Node by Nodeflow Data
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult UpdateFlowData(IFormCollection form)
        {
            bool status = false;
            string message = "";
            try
            {
                string _flowdata = form["_flowdata"];
                string _botId = form["botid"];
                int botId = 0;
                int.TryParse(_botId, out botId);
                var botFlow = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, workContext.CurrentUser.UserId).Result;
                if (botFlow != null)
                {
                    botFlow.FlowData = _flowdata;
                    campaignFlowService.UpdateAsync(botFlow);
                }
                status = true;
                var jsonResult = Json(new { status = status, Message = message });
                return jsonResult;
            }
            catch (Exception ex)
            {
                var jsonResult = Json(new { status = status, Message = "Failed : " + ex.ToString() });
                return jsonResult;
            }
        }
        #endregion

        #region DeleteNode
        /// <summary>
        /// Author : Roshni
        /// Delete Node by campaignflow Id
        /// </summary>
        /// <param name="botId"></param>
        /// <param name="nodeId"></param>
        /// <returns></returns>
        [HttpGet]
        public JsonResult DeleteNodeFlow(int botId, string nodeId)
        {
            bool status = false;
            try
            {
                int userId = workContext.CurrentUser.UserId;
                CampaignsFlow bot;
                bot = campaignFlowService.GetCampaignFlowsModelByFlowId(botId, userId).Result;
                if (bot == null)
                {
                    return Json(new { status = status, Message = "Failed : Invalid bot details please reload the page." });
                }
                var parameters = new DynamicParameters();
                List<string> nodeIds = new List<string>();

                var chatFlowList = campaignNodeFlowService.GetChatBotNodeFlowsTopToBottomByCampaignNodeFlowId(nodeId);
                if (chatFlowList != null)
                {
                    foreach (var item in chatFlowList.Result.ToList().OrderByDescending(x => x.IndexId))
                    {
                        nodeIds.Add(item.ChatBotNodeFlowId);
                        campaignNodeFlowService.DeleteCampaignNodeFlowsbyNodeIdAsync(item.ChatBotNodeFlowId, botId, userId);
                    }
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
                return Json(new { status = status, Message = "Failed : " + ex.ToString() });
            }
        }
        #endregion
    }
}
