using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OmniApp.Common.Infrastructure;
using OmniApp.Data.DBModels;
using OmniApp.Domain.MvcGridData;
using OmniApp.Services.RepoInterfaces;
using OmniApp.UI.Controllers;

namespace OmniApp.UI.Areas.IVR.Controllers
{
    [Authorize]
    [Area("IVR")]
    [Route("[area]/[controller]/[action]")]
    public class DepartmentController(IDepartmentService departmentService, IWorkContext workContext) : BaseController
    {
        /// <summary>
        /// Author :  Mayuri
        /// To create View of this Action result
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            return View();
        }

        /// <summary>
        /// Author :  Mayuri
        /// This Method Get List Using Default grid list method from Department Table and Bind in MVC Gridview
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="departmentName"></param>
        /// <param name="page"></param>
        /// <param name="rows"></param>
        /// <returns>Return Departments List</returns>
        [HttpGet]
        public virtual async Task<IActionResult> DepartmentList(string userId = "", string departmentName = "", int page = 1, int? rows = null)
        {
            IDictionary<string, string> searchKeyValue = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(userId))
                searchKeyValue.Add("UserId", userId);
            if (!string.IsNullOrEmpty(departmentName))
                searchKeyValue.Add("DepartmentName", departmentName);

            List<DataSourceFilter> whereFilter = new List<DataSourceFilter>();
            whereFilter.Add(new DataSourceFilter { FilterType = FilterType.NotEqual, Column = "DepartmentId", ColumnValue = 0 });
            DataSourceRequest request = new DataSourceRequest { Page = page, Rows = (rows ?? 10), SearchKeyValue = searchKeyValue, WhereFilter = whereFilter };
            DataSourceResult result = await departmentService.GetListForGrid(request);
            ViewBag.TotalRows = result.Total;
            if (HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_IndexGrid", result.Data);
            }
            return PartialView("_IndexGrid", result.Data);
        }

        /// <summary>
        /// Author :  Mayuri
        /// Get DepartmentDetailByDepartmentId from Department Table
        /// </summary>
        /// <param name="departmentId"></param>
        /// <returns>Return DepartmentDetail Model</returns>
        [HttpGet]
        public virtual async Task<IActionResult> GetDepartment(int departmentId)
        {
            Department model = await departmentService.GetByIdAsync(departmentId);
            return PartialView("_AddOrEditDepartment", model);
        }
        /// <summary>
        /// Author :  Mayuri
        /// This Method Add or Edit Department
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddUpdateDepartmentData(Department model)
        {
            try
            {
                var user = workContext.CurrentUser;
                if (model.DepartmentId == 0)
                {
                    if (!await departmentService.IsDeptExistByUserIdAsync(model.DepartmentName, user.UserId))
                    {
                        Department objDepartment = new Department
                        {
                            DepartmentName = model.DepartmentName,
                            Status = model.Status,
                            CreatedDateTime = DateTime.Now,
                            UserId = user.UserId
                        };
                        await departmentService.AddAsync(objDepartment);
                        return Json(new { success = true, message = "Department Added Successfully." });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Department Name already exists!.." });
                    }                  
                }
                else
                {
                    var objDepartment = await departmentService.GetByIdAsync(model.DepartmentId);
                    if (objDepartment != null)
                    {                      
                        objDepartment.DepartmentName = model.DepartmentName;
                        objDepartment.Status = model.Status;
                        objDepartment.CreatedDateTime = DateTime.Now;
                        objDepartment.UserId = user.UserId;
                        await departmentService.UpdateAsync(objDepartment);
                    }
                    return Json(new { success = true, message = "Department Updated Successfully." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Author :  Mayuri
        /// Delete DepartmentDetailByDepartmentId from Remarks Table
        /// </summary>
        /// <param name="departmentId"></param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteDepartment(int departmentId)
        {
            string message = string.Empty;
            try
            {
                var result = await departmentService.DeleteAsync(departmentId);
                if (result != 0)
                {
                    message = "Department Deleted SuccessFully !!";
                    return Json(new { success = true, message = message });
                }
                else
                {
                    message = "Occured while we are deleting Department !!";
                    return Json(new { success = false, message = message });
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}

