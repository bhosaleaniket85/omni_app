using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Domain;
using OmniApp.Domain.Commons;
using OmniApp.Domain.UserModels;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;
using OmniApp.UI.Models;

namespace OmniApp.UI.Areas.Admin.Controllers
{
    [Authorize(Roles = RoleNames.AdminAndReseller)]
    [Area("Admin")]
    [Route("[area]/[controller]/[action]")]
    public class ClientTreeListController(IUsersService usersService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Nisha
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var users = await usersService.GetAllAsync();
            List<UserTreeList> userTreeLists = users.Select(s => new UserTreeList
            {
                UserId = s.UserId,
                UserName = s.UserName,
                ParentId = s.ParentId <= 0 ? 0 : (int)s.ParentId
            }).ToList();
            int userId = workContext.CurrentUser.UserId;
            var viewModel = await CreateClientTreeView(userTreeLists, userId, null);
            return View(viewModel);
        }

        /// <summary>
        /// Author :  Nisha
        /// To get the records for client tree View
        /// </summary>
        /// <param name="source"></param>
        /// <param name="parentId"></param>
        /// <param name="parentNode"></param>
        /// <returns></returns>
        //private async Task<List<TreeNodeViewModel>> CreateClientTreeView(List<UserTreeList> source, int parentId, TreeNodeViewModel parentNode)
        //{
        //    List<TreeNodeViewModel> treeNodes = new List<TreeNodeViewModel>();
        //    List<UserTreeList> newList;
        //    if (parentId == (int)EnumUserRoles.Admin)
        //    {
        //        newList = source.Where(a => (a.ParentId == 0 || a.ParentId == 1) && a.UserId != parentId).ToList();
        //    }
        //    else
        //    {
        //        newList = source.Where(a => a.ParentId.Equals(parentId)).ToList();
        //    }
        //    foreach (var i in newList)
        //    {
        //        string userName = i.UserName;
        //        string userBalance = " [ T = " + await usersService.GetUserBalanceByUserIdAndCredit(i.UserId, EnumChannelType.SMS) +
        //                             " | P = " + await usersService.GetUserBalanceByUserIdAndCredit(i.UserId, EnumChannelType.SMS) + " ]";
        //        var newnode = new TreeNodeViewModel
        //        {
        //            UserName = userName,
        //            UserBalance = userBalance
        //        };
        //        if (parentNode == null)
        //        {
        //            treeNodes.Add(newnode);
        //        }
        //        else
        //        {
        //            parentNode.ChildNodes.Add(newnode);
        //        }
        //        await CreateClientTreeView(source, i.UserId, newnode);
        //    }
        //    return treeNodes;
        //}
        private async Task<List<TreeNodeViewModel>> CreateClientTreeView(List<UserTreeList> source, int parentId, TreeNodeViewModel parentNode)
        {
            List<TreeNodeViewModel> treeNodes = new List<TreeNodeViewModel>();
            List<UserTreeList> newList;

            if (parentId == (int)EnumUserRoles.Admin)
            {
                newList = source.Where(a => (a.ParentId == 0 || a.ParentId == 1) && a.UserId != parentId).ToList();
            }
            else
            {
                newList = source.Where(a => a.ParentId.Equals(parentId)).ToList();
            }

            foreach (var i in newList)
            {
                string userName = i.UserName;
                string userBalance = " [ T = " + await usersService.GetUserBalanceByUserIdAndCredit(i.UserId) +
                                     " | P = " + await usersService.GetUserBalanceByUserIdAndCredit(i.UserId) + " ]";

                var newnode = new TreeNodeViewModel
                {
                    UserName = userName,
                    UserBalance = userBalance
                };

                if (parentNode == null)
                {
                    treeNodes.Add(newnode);
                }
                else
                {
                    parentNode.ChildNodes.Add(newnode);
                }

                await CreateClientTreeView(source, i.UserId, newnode);
            }

            return treeNodes;
        }

    }
}