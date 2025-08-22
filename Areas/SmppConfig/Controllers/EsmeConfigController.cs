using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;
using System.Net.NetworkInformation;
using System.Security.Cryptography;

namespace OmniApp.UI.Areas.SmppConfig.Controllers
{
    /// <summary>
    /// Author :  Zeni
    /// Esme is equal to smpp client
    /// </summary>
    [Authorize(Roles = RoleNames.Admin)]
    [Area("SmppConfig")]
    [Route("[area]/[controller]/[action]")]
    public class EsmeConfigController(ISmppGatewayService smppGatewayService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        #region GridList
        [HttpGet]
        public virtual async Task<IActionResult> GatewayList(Int32? page, Int32? rows, string GatewayName = "", string IPAddress = "")
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(GatewayName))
                searchKeyValue.Add("GatewayName", GatewayName);
            if (!string.IsNullOrEmpty(IPAddress))
                searchKeyValue.Add("IPAddress", IPAddress);

            DataSourceRequest request = new DataSourceRequest { Page = (page - 1 ?? 0), Rows = (rows ?? 10), SearchKeyValue = searchKeyValue };
            DataSourceResult result = await smppGatewayService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }
        #endregion

        #region Add/Edit/Delete
        /// <summary>
        /// Author :  Zeni/Rahul
        /// Delete Gateways from Database by gatewayId 
        /// </summary>
        /// <param name="gatewayId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteGateway(int gatewayId)
        {
            string message = string.Empty;
            try
            {
                if (gatewayId > 0)
                {
                    if (!smppGatewayService.CheckGatewayDefineInRouteByGatewayId(gatewayId).Result)
                    {
                        var result = smppGatewayService.DeleteAsync(gatewayId).Result;
                        if (result != 0)
                        {
                            //TempData["SuccessMsg"] = "Gateway Deleted SuccessFully !!";
                            return Json(new { success = true, message = "Gateway Deleted SuccessFully !!" });
                        }
                        else
                        {
                            //TempData["ErrorMsg"] = "Error Occured while we are deleting Gateway !!";
                            return Json(new { success = false, message = "Error Occured while we are deleting Gateway !!" });
                        }
                    }
                    else
                    {
                        //TempData["ErrorMsg"] = "Can not delete this Gateway as this Gateway already configured in Route.";
                        return Json(new { success = false, message = "Can not delete this Gateway as this Gateway already configured in Route." });
                    }
                }
                else
                {
                    //TempData["ErrorMsg"] = "No Gateway Found.";
                    return Json(new { success = false, message = "No Gateway Found." });
                }
            }
            catch (Exception ex)
            {
                message = "Error#" + ex.Message;
                return Json(new { success = false, message = message });

            }
        }
        /// <summary>
        /// Author :  Zeni/Rahul
        /// Get Gateways details by gatewayId 
        /// </summary>
        /// <param name="gatewayId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetGateway(int gatewayId = 0)
        {
            try
            {
                // Author: Aamin change for add operation work
                Gateways gateway;
                if (gatewayId == 0)
                {
                    gateway = new Gateways
                    {
                        GatewayId = 0
                    };
                }
                else
                {
                    gateway = await smppGatewayService.GetByIdAsync(gatewayId);

                    if (gateway == null)
                    {
                        return Json(new { success = false, message = "Gateway not found" });
                    }
                }

                return PartialView("_AddEditGateway", gateway);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Rahul
        /// This Method Add / Edit Gateways
        /// </summary>
        /// <param name="form"></param>
        /// <returns></returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOrEditGateway(Gateways model)
        {
            try
            {
                Gateways gateway = model.GatewayId == 0
                    ? new Gateways
                    {
                        AutoReconnectDelay = 5000,
                        ModifyDate = DateTime.Now
                    }
                    : await smppGatewayService.GetByIdAsync(model.GatewayId);

                if (gateway == null)
                {
                    //if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    //    return Json(new { success = false, message = "Gateway not found." });
                    return Json(new { success = false, message = "Gateway not found." });

                    //ErrorNotification("Gateway not found.");
                    //return RedirectToAction("Index");
                }

                // Set all the properties
                gateway.GatewayName = model.GatewayName;
                gateway.IPAddress = model.IPAddress;
                gateway.SystemId = model.SystemId;
                gateway.Password = model.Password;
                gateway.IsActive = model.IsActive;
                gateway.OpenTime = model.OpenTime;
                gateway.CloseTime = model.CloseTime;
                gateway.KeepAliveInterval = model.KeepAliveInterval;
                gateway.GsmEncoding = model.GsmEncoding;
                gateway.WindowSize = model.WindowSize;
                gateway.InterfaceVersion = model.InterfaceVersion;
                gateway.AddressNPI = model.AddressNPI;
                gateway.AddressTON = model.AddressTON;
                gateway.DestAddressNPI = model.DestAddressNPI;
                gateway.DestAddressTON = model.DestAddressTON;
                gateway.AsyncMode = model.AsyncMode;
                gateway.SystemType = model.SystemType;
                gateway.SourceAddressPrefix = model.SourceAddressPrefix;
                gateway.IsHashGateway = model.IsHashGateway;
                gateway.TelemarketerId = model.TelemarketerId;
                gateway.TxPort = model.TxPort;
                gateway.RxPort = model.RxPort;
                gateway.TxSessions = model.TxSessions;
                gateway.RxSessions = model.RxSessions;
                gateway.ModifyDate = DateTime.Now;
                gateway.ValidityPeriod = model.ValidityPeriod;

                if (model.GatewayId == 0)
                {
                    await smppGatewayService.AddAsync(gateway);

                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = true, message = "Gateway Added Successfully." });

                    return Json(new { success = true, message = "Gateway Added Successfully." });

                    //SuccessNotification("Gateway Added Successfully.", true);
                }
                else
                {
                    await smppGatewayService.UpdateAsync(gateway);

                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        return Json(new { success = true, message = "Gateway Updated Successfully." });

                    return Json(new { success = true, message = "Gateway Updated Successfully." });

                    //SuccessNotification("Gateway Updated Successfully.", true);
                }

                //return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return Json(new { success = false, message = ex.Message });

                return Json(new { success = false, message = ex.Message });

                //ErrorNotification(ex.Message);
                //return RedirectToAction("Index");
            }
        }

        #endregion
        #region Fetch Tcp details

        /// <summary>
        /// /Author: Rahul
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <param name="txPort"></param>
        /// <param name="rxPort"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> FetchTcpState(string ipAddress, int txPort, int rxPort)
        {
            try
            {
                string localIPAddress = GetLocalIPAddress();
                string gatewayName = await smppGatewayService.GetGatewayNameByConnectionDetailsAsync(ipAddress, txPort, rxPort);
                if (string.IsNullOrEmpty(gatewayName))
                {
                    return Json(new { success = false, message = "No matching gateway found." });
                }
                TcpState connectionState = GetTcpConnectionState(ipAddress, txPort, rxPort);
                var tcpStateData = new
                {
                    success = true,
                    tcpStates = new[]
                    {
                new
                {
                    LocalIPAddress = localIPAddress,
                    RemoteIPAddress = ipAddress,
                    LocalPort = txPort,
                    RemotePort = rxPort,
                    State = connectionState.ToString(),
                    ConnectionStat = GetConnectionStatHtml(connectionState)
                }
            }
                };

                return Json(tcpStateData);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        private string GetLocalIPAddress()
        {
            string localIP = "NA";
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        localIP = ip.ToString();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                localIP = "Error: " + ex.Message;
            }
            return localIP;
        }
        /// <summary>
        /// Author :Rahul
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <param name="txPort"></param>
        /// <param name="rxPort"></param>
        /// <returns></returns>
        private TcpState GetTcpConnectionState(string ipAddress, int txPort, int rxPort)
        {
            var ipProperties = IPGlobalProperties.GetIPGlobalProperties();
            var tcpConnections = ipProperties.GetActiveTcpConnections();
            foreach (var connection in tcpConnections)
            {
                if (connection.LocalEndPoint.Address.ToString() == ipAddress &&
                    connection.LocalEndPoint.Port == txPort &&
                    connection.RemoteEndPoint.Port == rxPort)
                {
                    return connection.State;
                }
            }
            return TcpState.Unknown;
        }

        public class TCPConnectionState
        {
            public System.Net.IPAddress LocalIpAddress { get; set; }
            public System.Net.IPAddress RemoteIpAddress { get; set; }
            public int LocalPort { get; set; }
            public int RemotePort { get; set; }
            public TcpState State { get; set; }
            public string ConnectionStat
            {
                get
                {
                    string connectionStat = "<font color='gray'>NA</font>";
                    switch (State)
                    {
                        case TcpState.CloseWait:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.CloseWait.ToString() + "</span>";
                            break;
                        case TcpState.Closed:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.Closed.ToString() + "</span>";
                            break;
                        case TcpState.Closing:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.Closing.ToString() + "</span>";
                            break;
                        case TcpState.DeleteTcb:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.DeleteTcb.ToString() + "</span>";
                            break;
                        case TcpState.Established:
                            connectionStat = "<span class=\"label label-success\">" + TcpState.Established.ToString() + "</span>";
                            break;
                        case TcpState.FinWait1:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.FinWait1.ToString() + "</span>";
                            break;
                        case TcpState.FinWait2:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.FinWait2.ToString() + "</span>";
                            break;
                        case TcpState.LastAck:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.LastAck.ToString() + "</span>";
                            break;
                        case TcpState.Listen:
                            connectionStat = "<span class=\"label label-success\">" + TcpState.Listen.ToString() + "</span>";
                            break;
                        case TcpState.SynReceived:
                            connectionStat = "<span class=\"label label-warning\">" + TcpState.SynReceived.ToString() + "</span>";
                            break;
                        case TcpState.SynSent:
                            connectionStat = "<span class=\"label label-warning\">" + TcpState.SynSent.ToString() + "</span>";
                            break;
                        case TcpState.TimeWait:
                            connectionStat = "<span class=\"label label-important\">" + TcpState.TimeWait.ToString() + "</span>";
                            break;
                        case TcpState.Unknown:
                            connectionStat = "<span class=\"label label-info\">" + TcpState.Unknown.ToString() + "</span>";
                            break;
                        default:
                            break;
                    }
                    return connectionStat;
                }
            }

        }
        private string GetConnectionStatHtml(TcpState connectionState)
        {
            string connectionStat = "<font color='gray'>NA</font>";
            switch (connectionState)
            {
                case TcpState.CloseWait:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.CloseWait.ToString() + "</span>";
                    break;
                case TcpState.Closed:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.Closed.ToString() + "</span>";
                    break;
                case TcpState.Closing:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.Closing.ToString() + "</span>";
                    break;
                case TcpState.DeleteTcb:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.DeleteTcb.ToString() + "</span>";
                    break;
                case TcpState.Established:
                    connectionStat = "<span class=\"label label-success\">" + TcpState.Established.ToString() + "</span>";
                    break;
                case TcpState.FinWait1:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.FinWait1.ToString() + "</span>";
                    break;
                case TcpState.FinWait2:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.FinWait2.ToString() + "</span>";
                    break;
                case TcpState.LastAck:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.LastAck.ToString() + "</span>";
                    break;
                case TcpState.Listen:
                    connectionStat = "<span class=\"label label-success\">" + TcpState.Listen.ToString() + "</span>";
                    break;
                case TcpState.SynReceived:
                    connectionStat = "<span class=\"label label-warning\">" + TcpState.SynReceived.ToString() + "</span>";
                    break;
                case TcpState.SynSent:
                    connectionStat = "<span class=\"label label-warning\">" + TcpState.SynSent.ToString() + "</span>";
                    break;
                case TcpState.TimeWait:
                    connectionStat = "<span class=\"label label-important\">" + TcpState.TimeWait.ToString() + "</span>";
                    break;
                case TcpState.Unknown:
                    connectionStat = "<span class=\"label label-info\">" + TcpState.Unknown.ToString() + "</span>";
                    break;
                default:
                    break;
            }
            return connectionStat;
        }
        #endregion
    }
}
