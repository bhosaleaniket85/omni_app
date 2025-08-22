using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain.Domain;
using OmniApp.Services.RepoInterfaces;

namespace OmniApp.UI.Controllers
{
    public class CreditController(IWorkContext workContext, IUserWalletBalanceService userWalletBalanceService) : BaseController
    {
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetBalanceDetailsAsync()
        {
            var userWalletBalance = await userWalletBalanceService.GetByUserIdAsync(workContext.CurrentUser.UserId);
            decimal totalWallet = userWalletBalance.Sum(item => item.WalletBalance);
            decimal virtualBalance = userWalletBalance.Sum(item => item.OversellBalance);
            var model = new BalanceViewModel
            {
                WalletBalance = totalWallet,
                VirtualBalance = virtualBalance
            };
            return PartialView("_BalanceDetails", model);
        }
    }
}
