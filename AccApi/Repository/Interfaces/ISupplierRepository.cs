using AccApi.Repository.View_Models;
using AccApi.Repository.View_Models.Common;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AccApi.Repository.Interfaces
{
    public interface ISupplierRepository
    {
        List<Supplier> SupplierList(int packID);
        
        DataTablesResponse<Supplier> GetSuppliers(DataTablesRequest dtRequest);

        bool AddSupplier(List<Supplier> sups);
        bool UpdateSupplier(Supplier sup);
        bool SupplierEmailExists(string email, int excludeSupId);
        bool DeleteSupplier(int id);

        Task<bool> UpdatePortalAccountFlag(SupplierPortalAccountFlagViewModel model);

        List<Supplier> GetSupplierList_NotAssignetPackage(int packID, int portalStatus, string CostConn);

        Task<ResponseModel<bool>> Register(List<RegisterModel> model);
    }
}
