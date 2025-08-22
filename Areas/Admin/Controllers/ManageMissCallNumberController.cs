using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OmniApp.Common;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.UI.Controllers;
using Wangkanai.Extensions;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]

    public class ManageMissCallNumberController(INumberBasketService numberBasketService, IUsersService usersService , IWorkContext workContext) : BaseController
    {
        #region Other method
        public async Task<IActionResult> Index(int? id)
        {
            var usersList = await usersService.GetAllAsync();
            var senderList = usersList.Select(c => new SelectListItem
            {
                Text = c.UserName,
                Value = c.UserId.ToString()
            }).ToList();
            ViewBag.SenderIdList = new SelectList(senderList, "Value", "Text");
            return View();
        }
        #endregion

        #region Grid Data
        /// <summary>
        /// Author :  Rahul
        /// This Method will be show the NUmberlist in GridView
        /// </summary>
        /// <param name="ChannelId"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return SenderList </returns>
        [HttpGet]
        public virtual async Task<IActionResult> NumberList(string ChannelId = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(ChannelId))
                searchKeyValue.Add("ChannelId", ChannelId);
          
            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "UserId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await numberBasketService.GetListForGrid(request);

            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        #endregion

        #region AddEditDelete
        /// <summary>
        /// Author :Rahul
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddEditNumber(NumberBasket model)
        {
            try
            {
                if (!ValidateControls(model, out string message))
                {
                    return Json(new { success = false, message });
                }

                var user = workContext.CurrentUser;

                if (model.NumberBasketId > 0)
                {
                    var existing = await numberBasketService.GetByIdAsync(model.NumberBasketId);
                    if (existing != null)
                    {
                        existing.UserId = user.UserId;
                        existing.ChannelId = model.ChannelId;
                        existing.IsAvailable = model.IsAvailable;
                        existing.Status = model.Status;
                        existing.ExpiryDateTime = model.ExpiryDateTime;
                        existing.ResellerUserId = model.ResellerUserId;

                        await numberBasketService.UpdateAsync(existing);
                        return Json(new { success = true, message = "Channel updated successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Number basket not found." });
                    }
                }
                else
                {
                    var newNumber = new NumberBasket
                    {
                        UserId = user.UserId,
                        ChannelId = model.ChannelId,
                        IsAvailable = model.IsAvailable,
                        Status = model.Status,
                        ExpiryDateTime = model.ExpiryDateTime,
                        ResellerUserId = model.ResellerUserId
                    };

                    await numberBasketService.AddAsync(newNumber);
                    return Json(new { success = true, message = "Channel added successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }


        /// <summary>
        /// Author:Rahul
        /// </summary>
        /// <param name="model"></param>
        /// <param name="message"></param>
        /// <returns></returns>
        public bool ValidateControls(NumberBasket model, out string message)
        {
            message = string.Empty;
            bool isValid = true;

            // Validate ChannelId
            if (string.IsNullOrEmpty(model.ChannelId))
            {
                message = "Number cannot be blank.";
                isValid = false;
            }
            else if (model.ChannelId.Length != 10) 
            {
                message = "Number must be like 9876543210.";
                isValid = false;
            }
            if (model.ExpiryDateTime <= DateTime.Now)
            {
                message = "Expiry date must be in the future.";
                isValid = false;
            }

            return isValid;
        }
        /// <summary>
        /// Author:Rahul
        /// </summary>
        /// <param name="numberBasketId"></param>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetNumber(int numberBasketId)
        {
            try
            {
                if (numberBasketId == 0)
                {
                    return Json(new { success = false, message = "Invalid Id" });
                }
                var list = await numberBasketService.GetByIdAsync(numberBasketId);
                if (list == null)
                {
                    return Json(new { success = false, message = "ID not found" });
                }
                var usersList = await usersService.GetAllAsync();
                var senderList = usersList.Select(c => new SelectListItem
                {
                    Text = c.UserName,
                    Value = c.UserId.ToString()
                }).ToList();
                ViewBag.SenderIdList = new SelectList(senderList, "Value", "Text");
                return PartialView("_AddEditNumber", list);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author:Rahul
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> DeleteNumberBasket(long id)
        {
            try
            {
                var numberBasket = await numberBasketService.GetByIdAsync(id);

                if (numberBasket == null)
                {
                    return Json(new { success = false, message = "ID not found." });
                }
                bool deleteSuccess = await numberBasketService.DeleteNumAsync(id);
                if (deleteSuccess)
                {
                    return Json(new { success = true, message = " deleted successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "Failed to delete." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #endregion
    }
}
