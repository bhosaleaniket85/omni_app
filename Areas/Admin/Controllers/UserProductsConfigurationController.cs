using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Domain.UserProductsModel;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class UserProductsConfigurationController(IUsersService usersService, IRoutingService routingService, ISmsUserSettingsService smsUserSettingsService, IRCSUserSettingsService rCSUserSettingsService, IWorkContext workContext, IUserInProductsService userInProductsService, IVoiceUserSettingService voiceUserSettingService) : BaseController
    {
        /// <summary>
        /// Author :  Aamin
        /// It will create view for Products display based on userId
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<IActionResult> Index(int userId)
        {
            Users user = await usersService.GetByIdAsync(userId);
            var assignedRecords = await userInProductsService.GetAccessProductsByUserId(userId);
            var currentUser = workContext.CurrentUser;

            List<int> resellerProductIds = new List<int>();
            bool isReseller = (int)EnumUserRoles.Reseller == currentUser.RoleId;

            if (isReseller)
            {
                resellerProductIds = await workContext.GetAllowedProductIdsAsync();
            }

            var allProducts = Enum.GetValues(typeof(EnumProducts))
          .Cast<EnumProducts>()
          .Where(p => p != (EnumProducts)1000 && p != (EnumProducts)11 && p != (EnumProducts)12)
          .Select(p =>
          {
              var dbRecord = assignedRecords.FirstOrDefault(r => r.ProductId == (int)p);

              bool isSelected = dbRecord != null && !dbRecord.IsProductHide; // assigned only if not hidden
              bool isHidden = dbRecord?.IsProductHide ?? false; // default false when no entry
              bool canAssign = !isReseller || resellerProductIds.Contains((int)p);

              return new ProductCheckboxItem
              {
                  ProductId = (int)p,
                  Name = p.ToString(),
                  IsSelected = isSelected,
                  IsProductHide = isHidden,
                  CanEdit = canAssign
              };
          }).ToList();


            var model = new UserProductSelectionViewModel
            {
                UserId = userId,
                RouteId = 0,
                Products = allProducts
            };

            return View(model);
        }

        #region AddEditProduct Method
        /// <summary>
        /// Author :  Aamin
        /// It will add or edit products into user in product table and relative product specific table
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddEditProducts(UserProductSelectionViewModel model)
        {
            try
            {
                await userInProductsService.AssignProductsToUserWithVisibility(model.UserId, model.Products);

                var selectedProductIds = model.Products
                    .Where(p => p.IsSelected) // updated to IsSelected
                    .Select(p => p.ProductId)
                    .ToList();

                foreach (var productId in selectedProductIds)
                {
                    switch ((EnumProducts)productId)
                    {
                        case EnumProducts.SMS:
                            var smsExists = await smsUserSettingsService.GetByUserIdAsync(model.UserId);
                            if (smsExists == null)
                                await smsUserSettingsService.AddAsync(new SmsUserSettings
                                {
                                    UserId = model.UserId,
                                    ProductId = productId
                                });

                            var routeExists = await routingService.GetDefaultRoutesByUserId(model.UserId);
                            if (routeExists == null)
                                await routingService.AddToUserInRouting(new UserInRoute
                                {
                                    RouteId = model.RouteId,
                                    UserId = model.UserId
                                });
                            break;

                        case EnumProducts.Voice:
                            var voiceExists = await voiceUserSettingService.GetUserSettings(model.UserId);
                            if (voiceExists == null)
                                await voiceUserSettingService.AddAsync(new VoiceUserSettings
                                {
                                    UserId = model.UserId,
                                    AllowedAgent = 5,
                                    StartTime = TimeSpan.FromHours(9),
                                    EndTime = TimeSpan.FromHours(20),
                                    TransCuttingLimit = 0,
                                    TransCuttingPercentage = 0,
                                    ResellerEnabledForCutting = false,
                                    IsDeliveryBaseUser = false,
                                    CreditAdjustmentDays = 0,
                                    SecureReportingEnabled = false,
                                    IsAPIUser = false,
                                    IsRetryModeEnabled = false,
                                    IsFileApprovalRights = false,
                                    IsCLIMode = false,
                                    IsIVRPlanEnabled = false,
                                    AutoRefundDeliveryStatus = "0",
                                    CuttingEnabled = false,
                                    IsOverSellingUser = false,
                                    LowCreditNotification = false,
                                    LowCreditUnit = 0,
                                    EmailLowCreditNotification = false,
                                    LowCreditEmailId = "0",
                                    VoiceLowCreditNotification = false,
                                    LowCreditVoiceNumbers = "0",
                                    AssignedVoicePlan = 0,
                                    IsTTSUserEnabled = false
                                });
                            break;

                        case EnumProducts.RCSMessage:
                            var rcsExists = await rCSUserSettingsService.GetByUserIdAsync(model.UserId);
                            if (rcsExists == null)
                                await rCSUserSettingsService.AddAsync(new RCSUserSettings
                                {
                                    UserId = model.UserId
                                });
                            break;
                    }
                }

                return Json(new { success = true, message = "Products updated successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while saving the products.", error = ex.Message });
            }
        }


        #endregion

    }
}
