using AccApi.Data_Layer;
using AccApi.Repository.Interfaces;
using AccApi.Repository.Models;
using AccApi.Repository.Models.MasterModels;
using AccApi.Repository.View_Models;
using AccApi.Repository.View_Models.Request;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Nancy.Extensions;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using Syncfusion.XlsIO;
using Syncfusion.XlsIORenderer;
using Syncfusion.Pdf;
using System.IO;

namespace AccApi.Repository.Managers
{
    public class RevisionDetailsRepository : IRevisionDetailsRepository
    {
        private AccDbContext _costDBContext;
        //private PolicyDbContext _pdbContext;
        private MasterDbContext _mdbContext;
        private readonly IlogonRepository _logonRepository;
        private readonly GlobalLists _globalLists;

        MasterDbContext mdbcontext;
        IConfiguration configuration;

        public RevisionDetailsRepository(AccDbContext dbContext, PolicyDbContext pdbContext, MasterDbContext mdbContext, IlogonRepository logonRepository, GlobalLists globalLists)
        {
            //_dbContext = dbContext;
            //_pdbContext = pdbContext;
            _mdbContext = mdbContext;
            _logonRepository = logonRepository;
            _globalLists = globalLists;
            _costDBContext = new AccDbContext(_globalLists.GetAccDbconnectionString());
            //_pdbContext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
        }

        public List<LevelModel> GetRevisionDetails(int RevisionId, string itemDesc, string resource, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var supPackRev = _context.TblSupplierPackageRevisions.SingleOrDefault(b => (b.PrRevId == RevisionId));
            int PackageSuppliersID = (int)supPackRev.PrPackSuppId;

            var supPack = _context.TblSupplierPackages.Where(x => x.SpPackSuppId == PackageSuppliersID).FirstOrDefault();
            byte byBoq = (byte)((supPack.SpByBoq == null) ? 0 : supPack.SpByBoq);

            List<RevisionDetailsList> revDetailList = new List<RevisionDetailsList>();

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            if (byBoq == 1)
            {
                var revDtlQry = (from bb in _context.TblSupplierPackageRevisions 
                                 join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                 join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                 join o in _context.TblOriginalBoqVds on b.RdBoqItem equals o.ItemO
                                 where b.RdRevisionId == RevisionId && (b.IsNew == false || b.IsNew == null)
                                 && (b.IsAlternative == false || b.IsAlternative == null)
                                 && (itemDesc == null || o.DescriptionO.ToUpper().Contains(itemDesc.ToUpper()))
                                 select new RevisionDetailsList
                                 {
                                     RdRevisionId = b.RdRevisionId,
                                     RdResourceSeq = b.RdResourceSeq,
                                     RdPrice = b.RdPrice,
                                     RdMissedPrice = b.RdMissedPrice,
                                     RdBoqItem = b.RdBoqItem,
                                     RdItemDescription = o.DescriptionO,
                                     RdQty = b.RdQty,
                                     RdQuotationQty = b.RdQuotationQty,
                                     RdUnitRate = o.UnitRate,
                                     RdTotalBudget = o.Submitted,
                                     ExchangeRate = bb.PrExchRate,
                                     RdOriginalPrice = b.RdPriceOrigCurrency,
                                     TotalSupplierPrice = b.RdAssignedPrice,
                                     currency = bb.PrCurrency.ToString(),
                                     RdMissedPriceReason = b.RdMissedPriceReason,
                                     RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                     RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                     RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                     RdAddedItem = b.RdAddedItem,
                                     RdAddedItemOn = b.RdAddedItemOn,
                                     IsAlternative = b.IsAlternative,
                                     IsNew = b.IsNew,
                                     NewItemId = b.NewItemId,
                                     NewItemResourceId = b.NewItemResourceId,
                                     ParentItemO = b.ParentItemO,
                                     ParentResourceId = b.ParentResourceId,
                                     Unit = o.UnitO,
                                     Comments = b.RdComment,
                                     //L1 = o.L1,
                                     L2 = o.L2,
                                     L3 = o.L3,
                                     L4 = o.L4,
                                     L5 = o.L5,
                                     L6 = o.L6,
                                     C1 = o.C1,
                                     C2 = o.C2,
                                     C3 = o.C3,
                                     C4 = o.C4,
                                     C5 = o.C5,
                                     C6 = o.C6
                                 }).ToList();

                var revDtlQryNew = (from bb in _context.TblSupplierPackageRevisions 
                                    join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                    join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                    join item in _context.NewItems on b.NewItemId equals item.Id
                                    where b.RdRevisionId == RevisionId && (b.ItemCopiedFromRevision == 0 || b.ItemCopiedFromRevision == null)
                                    && (itemDesc == null || item.ItemDescription.ToUpper().Contains(itemDesc.ToUpper()))
                                    select new RevisionDetailsList
                                    {
                                        RdRevisionId = b.RdRevisionId,
                                        RdResourceSeq = b.RdResourceSeq,
                                        RdPrice = b.RdPrice,
                                        RdMissedPrice = b.RdMissedPrice,
                                        RdBoqItem = b.RdBoqItem,
                                        RdItemDescription = item.ItemDescription,
                                        RdQty = b.RdQty,
                                        RdQuotationQty = b.RdQuotationQty,
                                        RdUnitRate = b.RdPrice,
                                        RdTotalBudget = 0,
                                        ExchangeRate = bb.PrExchRate,
                                        RdOriginalPrice = b.RdPriceOrigCurrency,
                                        TotalSupplierPrice = b.RdAssignedPrice,
                                        currency = bb.PrCurrency.ToString(),
                                        RdMissedPriceReason = b.RdMissedPriceReason,
                                        RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                        RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                        RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                        RdAddedItem = b.RdAddedItem,
                                        RdAddedItemOn = b.RdAddedItemOn,
                                        IsAlternative = b.IsAlternative,
                                        IsNew = b.IsNew,
                                        NewItemId = b.NewItemId,
                                        NewItemResourceId = b.NewItemResourceId,
                                        ParentItemO = b.ParentItemO,
                                        ParentResourceId = b.ParentResourceId,
                                        Unit = item.UnitO,
                                        Comments = b.RdComment,
                                        //L1 = item.L1,
                                        L2 = item.L2,
                                        L3 = item.L3,
                                        L4 = item.L4,
                                        L5 = item.L5,
                                        L6 = item.L6,
                                        C1 = item.C1,
                                        C2 = item.C2,
                                        C3 = item.C3,
                                        C4 = item.C4,
                                        C5 = item.C5,
                                        C6 = item.C6
                                    }).ToList();

                var revDtlQryAlt = (from bb in _context.TblSupplierPackageRevisions
                                               join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                               join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                               join o in _context.TblOriginalBoqVds on b.ParentItemO equals o.ItemO
                                               where (b.RdRevisionId == RevisionId && b.IsAlternative == true) && (b.ItemCopiedFromRevision == 0 || b.ItemCopiedFromRevision == null)
                                              && (itemDesc == null || b.ItemDescription.ToUpper().Contains(itemDesc.ToUpper()))
                                               select new RevisionDetailsList
                                               {
                                                   RdRevisionId=b.RdRevisionId,
                                                   RdResourceSeq = b.RdResourceSeq,
                                                   RdPrice = b.RdPrice,
                                                   RdMissedPrice = b.RdMissedPrice,
                                                   RdBoqItem = b.RdBoqItem,
                                                   RdItemDescription = b.ItemDescription,
                                                   RdQty = b.RdQty,
                                                   RdQuotationQty = b.RdQuotationQty,
                                                   RdUnitRate = o.UnitRate,
                                                   RdTotalBudget = o.Submitted,
                                                   ExchangeRate = bb.PrExchRate,
                                                   RdOriginalPrice = b.RdPriceOrigCurrency,
                                                   TotalSupplierPrice = b.RdAssignedPrice,
                                                   currency = bb.PrCurrency.ToString(),
                                                   RdMissedPriceReason = b.RdMissedPriceReason,
                                                   RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                                   RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                                   RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                                   RdAddedItem = b.RdAddedItem,
                                                   RdAddedItemOn = b.RdAddedItemOn,
                                                   IsAlternative = b.IsAlternative,
                                                   IsNew = b.IsNew,
                                                   NewItemId = b.NewItemId,
                                                   NewItemResourceId = b.NewItemResourceId,
                                                   ParentItemO = b.ParentItemO,
                                                   ParentResourceId = b.ParentResourceId,
                                                   Unit = o.UnitO,
                                                   Comments=b.RdComment,
                                                   //L1 = o.L1,
                                                   L2 = o.L2,
                                                   L3 = o.L3,
                                                   L4 = o.L4,
                                                   L5 = o.L5,
                                                   L6 = o.L6,
                                                   C1 = o.C1,
                                                   C2 = o.C2,
                                                   C3 = o.C3,
                                                   C4 = o.C4,
                                                   C5 = o.C5,
                                                   C6 = o.C6
                                               }).ToList();

               revDetailList = revDtlQry;

               foreach (var itm in revDtlQryNew)
                    revDetailList.Add(itm);
               foreach (var itm in revDtlQryAlt)
                    revDetailList.Add(itm);
            }
            else
            {
                var revDtl = (from bb in _context.TblSupplierPackageRevisions 
                             join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                             join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                              //join c in _context.TblBoqVds on b.RdResourceSeq equals c.BoqResSeq
                              //join o in _context.TblOriginalBoqVds on c.BoqItem equals o.ItemO
                              //join e in _context.TblResources on c.BoqResSeq equals e.ResSeq
                             where (b.RdRevisionId == RevisionId) && b.IsAlternative == false && b.IsNew == false
                             //&& (itemDesc == null || o.DescriptionO.ToUpper().Contains(itemDesc.ToUpper()))
                             && (resource == null || b.ResourceDescription.ToUpper().Contains(resource.ToUpper())) 
                              select new RevisionDetailsList
                             {
                                 RdRevisionId = b.RdRevisionId,
                                 RdResourceSeq = b.RdResourceSeq,
                                 RdPrice = b.RdPrice,
                                 RdMissedPrice = b.RdMissedPrice,
                                 RdBoqItem = "", //ItemO,
                                 RdBoqItemDescription = "",//o.DescriptionO,
                                 RdItemDescription = b.ResourceDescription,
                                 RdQty = b.RdQty,
                                 RdQuotationQty = b.RdQuotationQty,
                                 RdUnitRate = b.RdBudUnitPrice,//c.BoqUprice,
                                 RdTotalBudget = (b.RdQty) * b.RdBudUnitPrice,//(c.BoqUprice),
                                 ExchangeRate = bb.PrExchRate,
                                 RdOriginalPrice = b.RdPriceOrigCurrency,
                                 TotalSupplierPrice = b.RdAssignedPrice,
                                 currency =  bb.PrCurrency.ToString(),
                                 RdMissedPriceReason = b.RdMissedPriceReason,
                                 RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                 RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                 RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                 RdAddedItem = b.RdAddedItem,
                                 RdAddedItemOn = b.RdAddedItemOn,
                                 IsAlternative = b.IsAlternative,
                                 IsNew = b.IsNew,
                                 NewItemId = b.NewItemId,
                                 NewItemResourceId = b.NewItemResourceId,
                                 ParentItemO = b.ParentItemO,
                                 ParentResourceId = b.ParentResourceId,
                                 Unit = b.BoqUnitMesure,
                                 Comments = b.RdComment,
                                 //L2 = o.L2,
                                 //L3 = o.L3,
                                 //L4 = o.L4,
                                 //L5 = o.L5,
                                 //L6 = o.L6,
                                 //C1 = o.C1,
                                 //C2 = o.C2,
                                 //C3 = o.C3,
                                 //C4 = o.C4,
                                 //C5 = o.C5,
                                 //C6 = o.C6
                             }).ToList();

                var revDtlNew= (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                join item in _context.NewItems on b.NewItemId equals item.Id
                                join newr in _context.NewItemResources on b.NewItemResourceId equals newr.Id
                                //join item in _context.NewItemResources on b.NewItemResourceId equals item.Id
                                //join o in _context.TblOriginalBoqVds on b.RdBoqItem equals o.ItemO
                                where b.RdRevisionId == RevisionId && b.IsNew == true
                                && (itemDesc == null || b.ItemDescription.ToUpper().Contains(itemDesc.ToUpper()))
                                && (resource == null || b.ResourceDescription.ToUpper().Contains(resource.ToUpper()))
                               select new RevisionDetailsList
                                {
                                    RdRevisionId = b.RdRevisionId,
                                    RdResourceSeq = b.RdResourceSeq,
                                    RdPrice = b.RdPrice,
                                    RdMissedPrice = b.RdMissedPrice,
                                    RdBoqItem = b.RdBoqItem,
                                    RdBoqItemDescription = b.ItemDescription,
                                    RdItemDescription = b.ResourceDescription,
                                    RdQty = b.RdQty,
                                    RdQuotationQty = b.RdQuotationQty,
                                    RdUnitRate = b.RdPrice,
                                    RdTotalBudget = (b.RdQty) * (b.RdPrice),
                                    ExchangeRate = bb.PrExchRate,
                                    RdOriginalPrice = b.RdPriceOrigCurrency,
                                    TotalSupplierPrice = b.RdAssignedPrice,
                                    currency = bb.PrCurrency.ToString(),
                                    RdMissedPriceReason = b.RdMissedPriceReason,
                                    RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                    RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                    RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                    RdAddedItem = b.RdAddedItem,
                                    RdAddedItemOn = b.RdAddedItemOn,
                                    IsAlternative = b.IsAlternative,
                                    IsNew = b.IsNew,
                                    NewItemId = b.NewItemId,
                                    NewItemResourceId = b.NewItemResourceId,
                                    ParentItemO = b.ParentItemO,
                                    ParentResourceId = b.ParentResourceId,
                                    Unit = newr.ResourceUnit,
                                    Comments = b.RdComment,
                                    //L2 = item.L2,
                                    //L3 = item.L3,
                                    //L4 = item.L4,
                                    //L5 = item.L5,
                                    //L6 = item.L6,
                                    //C1 = item.C1,
                                    //C2 = item.C2,
                                    //C3 = item.C3,
                                    //C4 = item.C4,
                                    //C5 = item.C5,
                                    //C6 = item.C6
                                }).ToList();

                var revDtlNewRes=(from bb in _context.TblSupplierPackageRevisions 
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                join o in _context.TblOriginalBoqVds on b.RdBoqItem equals o.ItemO
                                join newr in _context.NewItemResources on b.NewItemResourceId equals newr.Id
                                //join item in _context.NewItemResources on b.NewItemResourceId equals item.Id
                                //join n in _context.NewItems on b.NewItemId equals n.Id
                                where b.RdRevisionId == RevisionId && b.IsNew == true
                                && (itemDesc == null || b.ItemDescription.ToUpper().Contains(itemDesc.ToUpper()))
                                && (resource == null || b.ResourceDescription.ToUpper().Contains(resource.ToUpper()))
                                select new RevisionDetailsList
                                {
                                    RdRevisionId = b.RdRevisionId,
                                    RdResourceSeq = b.RdResourceSeq,
                                    RdPrice = b.RdPrice,
                                    RdMissedPrice = b.RdMissedPrice,
                                    RdBoqItem = b.RdBoqItem,
                                    RdBoqItemDescription = b.ItemDescription,
                                    RdItemDescription = b.ResourceDescription,
                                    RdQty = b.RdQty,
                                    RdQuotationQty = b.RdQuotationQty,
                                    RdUnitRate = b.RdPrice,
                                    RdTotalBudget = (b.RdQty) * (b.RdPrice),
                                    ExchangeRate = bb.PrExchRate,
                                    RdOriginalPrice = b.RdPriceOrigCurrency,
                                    TotalSupplierPrice = b.RdAssignedPrice,
                                    currency = bb.PrCurrency.ToString(),
                                    RdMissedPriceReason = b.RdMissedPriceReason,
                                    RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                    RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                    RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                    RdAddedItem = b.RdAddedItem,
                                    RdAddedItemOn = b.RdAddedItemOn,
                                    IsAlternative = b.IsAlternative,
                                    IsNew = b.IsNew,
                                    NewItemId = b.NewItemId,
                                    NewItemResourceId = b.NewItemResourceId,
                                    ParentItemO = b.ParentItemO,
                                    ParentResourceId = b.ParentResourceId,
                                    Unit = o.UnitO,
                                    Comments = b.RdComment,
                                    //L2 = o.L2,
                                    //L3 = o.L3,
                                    //L4 = o.L4,
                                    //L5 = o.L5,
                                    //L6 = o.L6,
                                    //C1 = o.C1,
                                    //C2 = o.C2,
                                    //C3 = o.C3,
                                    //C4 = o.C4,
                                    //C5 = o.C5,
                                    //C6 = o.C6
                                }).ToList();

                var revDtlAlt = (from bb in _context.TblSupplierPackageRevisions
                                 join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                 join b in _context.TblRevisionDetails on bb.PrRevId equals b.RdRevisionId
                                 //join o in _context.TblOriginalBoqVds on b.RdBoqItem equals o.ItemO
                                 where (b.RdRevisionId == RevisionId && b.IsAlternative == true)
                                 && (itemDesc == null || b.ItemDescription.ToUpper().Contains(itemDesc.ToUpper()))
                                 && (resource == null || b.ResourceDescription.ToUpper().Contains(resource.ToUpper()))
                                 select new RevisionDetailsList
                                 {
                                     RdRevisionId = b.RdRevisionId,
                                     RdResourceSeq = b.RdResourceSeq,
                                     RdPrice = b.RdPrice,
                                     RdMissedPrice = b.RdMissedPrice,
                                     RdBoqItem = b.RdBoqItem,
                                     RdBoqItemDescription = b.ItemDescription,
                                     RdItemDescription = b.ResourceDescription,
                                     RdQty = b.RdQty,
                                     RdQuotationQty = b.RdQuotationQty,
                                     RdUnitRate = b.RdPrice,
                                     RdTotalBudget = (b.RdQty) * (b.RdPrice),
                                     ExchangeRate = bb.PrExchRate,
                                     RdOriginalPrice = b.RdPriceOrigCurrency,
                                     TotalSupplierPrice = b.RdAssignedPrice,
                                     currency = bb.PrCurrency.ToString(),
                                     RdMissedPriceReason = b.RdMissedPriceReason,
                                     RdDiscount = ((b.RdDiscount == null) ? 0 : b.RdDiscount),
                                     RdPriceAfterDiscount = Math.Round((double)(b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)), 3),
                                     RdTotalPrice = Math.Round((double)((b.RdPrice - (b.RdPrice * ((b.RdDiscount == null) ? 0 : b.RdDiscount) / 100)) * b.RdQty), 3),
                                     RdAddedItem = b.RdAddedItem,
                                     RdAddedItemOn = b.RdAddedItemOn,
                                     IsAlternative = b.IsAlternative,
                                     IsNew = b.IsNew,
                                     NewItemId = b.NewItemId,
                                     NewItemResourceId = b.NewItemResourceId,
                                     ParentItemO = b.ParentItemO,
                                     ParentResourceId = b.ParentResourceId,
                                     Unit = b.BoqUnitMesure, //o.UnitO
                                     Comments = b.RdComment,
                                     //L2 = o.L2,
                                     //L3 = o.L3,
                                     //L4 = o.L4,
                                     //L5 = o.L5,
                                     //L6 = o.L6,
                                     //C1 = o.C1,
                                     //C2 = o.C2,
                                     //C3 = o.C3,
                                     //C4 = o.C4,
                                     //C5 = o.C5,
                                     //C6 = o.C6
                                 }).ToList();

                 revDetailList = revDtl;

                //foreach (var itm in revDtl)
                //    revDetailList.Add(itm);
                foreach (var itm in revDtlNew)
                    revDetailList.Add(itm);
                foreach (var itm in revDtlNewRes)
                    revDetailList.Add(itm);
                foreach (var itm in revDtlAlt)
                    revDetailList.Add(itm);             
            }

            foreach (var itm in revDetailList)
            {
                itm.currency = curList.Find(x => x.CurId.ToString() == itm.currency).CurCode;
            }
           


                var levels = revDetailList.Select(x => new LevelModel
            {
                LevelName = //(x.L1 != null ? "L1~" + x.L1 : "") +
                        (x.L2 != null ? "L2~" + x.L2 : "") +
                        (x.L3 != null ? "|L3~" + x.L3 : "") +
                        (x.L4 != null ? "|L4~" + x.L4 : "") +
                        (x.L5 != null ? "|L5~" + x.L5 : "") +
                        (x.L6 != null ? "|L6~" + x.L6 : "") +
                        (x.C1 != null ? "|C1~" + x.C1 : "") +
                        (x.C2 != null ? "|C2~" + x.C2 : "") +
                        (x.C3 != null ? "|C3~" + x.C3 : "") +
                        (x.C4 != null ? "|C4~" + x.C4 : "") +
                        (x.C5 != null ? "|C5~" + x.C5 : "") +
                        (x.C6 != null ? "|C6~" + x.C6 : "") 
            }).DistinctBy(x => x.LevelName).OrderBy(x => x.LevelName).ToList();


            if (levels != null)
            {
                foreach (var level in levels)
                {
                    level.Items = revDetailList.Select(x => new RevisionDetailsList
                    {
                        RdRevisionId = x.RdRevisionId,
                        RdBoqItem = x.RdBoqItem,//x.IsAlternative.HasValue && x.IsAlternative.Value ? (x.RdBoqItem + "-a" + x.RdRevisionId) : x.RdBoqItem,
                        RdBoqItemDescription=x.RdBoqItemDescription,
                        RdItemDescription = x.RdItemDescription,
                        Unit = x.Unit,
                        RdQty = x.RdQty,
                        RdQuotationQty = x.RdQuotationQty,
                        RdUnitRate = x.RdUnitRate,
                        RdPrice=x.RdPrice,
                        RdDiscount = x.RdDiscount,
                        RdPriceAfterDiscount = x.RdPriceAfterDiscount,
                        RdTotalPrice = x.RdTotalPrice,
                        Comments = x.Comments,
                        IsAlternative = x.IsAlternative,
                        IsNew = x.IsNew,
                        LevelName = //(x.L1 != null ? "L1~" + x.L1 : "") +
                             (x.L2 != null ? "L2~" + x.L2 : "") +
                             (x.L3 != null ? "|L3~" + x.L3 : "") +
                             (x.L4 != null ? "|L4~" + x.L4 : "") +
                             (x.L5 != null ? "|L5~" + x.L5 : "") +
                             (x.L6 != null ? "|L6~" + x.L6 : "") +
                             (x.C1 != null ? "|C1~" + x.C1 : "") +
                             (x.C2 != null ? "|C2~" + x.C2 : "") +
                             (x.C3 != null ? "|C3~" + x.C3 : "") +
                             (x.C4 != null ? "|C4~" + x.C4 : "") +
                             (x.C5 != null ? "|C5~" + x.C5 : "") +
                             (x.C6 != null ? "|C6~" + x.C6 : "") 

                    }).Where(x => x.LevelName == level.LevelName).OrderBy(a=>a.RdBoqItem).ToList();
                }
            }

            return levels;
            //return revDtlQry.ToList();
        }

        public bool AddRevision(int PackageSupplierId, DateTime PackSuppDate, IFormFile ExcelFile, int curId, double ExchRate,double discount,byte addedItem, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            if (addedItem != 1)  //add Items to Last Revision
            {
                int LastRevNo = GetMaxRevisionNumber(PackageSupplierId,CostConn);

                if (LastRevNo != -1)
                {
                    int i = LastRevNo;
                    do
                    {
                        var res = _context.TblSupplierPackageRevisions.SingleOrDefault(b => b.PrRevNo == i && b.PrPackSuppId == PackageSupplierId);
                        if (res != null)
                        {
                            res.PrRevNo = i + 1;
                            _context.SaveChanges();
                        }
                        i--;
                    }
                    while (i >= 0);
                }

                var result = new TblSupplierPackageRevision { PrRevNo = 0, PrPackSuppId = PackageSupplierId, PrTotPrice = 0, PrRevDate = PackSuppDate, PrCurrency = curId, PrExchRate = ExchRate };
                _context.Add<TblSupplierPackageRevision>(result);
                _context.SaveChanges();
            }

            //Get inserted Revison ID
            var Rev0 = _context.TblSupplierPackageRevisions.SingleOrDefault(b => (b.PrPackSuppId == PackageSupplierId) && (b.PrRevNo == 0));
            int revId = Rev0.PrRevId;

            var packageSupp = _context.TblSupplierPackages.Where(x => x.SpPackSuppId == PackageSupplierId).FirstOrDefault();
            byte byBoq = (byte)((packageSupp.SpByBoq == null) ? 0 : packageSupp.SpByBoq);

            if (!ImportRevisionDetail(revId, ExcelFile, byBoq, ExchRate, discount, addedItem,CostConn))
                return false;
            else
            {
                UpdateTotalPrice(revId, CostConn);
                return true;
            }
        }


        private bool ImportRevisionDetail(    int revId,    IFormFile ExcelFile,    byte byBoq,    double ExchRate,    double disc,    byte addedItem,    string CostConn)
        {
            if (ExcelFile == null || ExcelFile.Length <= 0)
            {
                return false;
            }

            bool ret = true;

            ExcelPackage.LicenseContext =                LicenseContext.NonCommercial;

            using (AccDbContext context =                new AccDbContext(CostConn))
            using (var transaction =                context.Database.BeginTransaction())
            {
                try
                {
                    using (Stream stream =
                        ExcelFile.OpenReadStream())
                    using (ExcelPackage package =
                        new ExcelPackage(stream))
                    {
                        if (
                            package.Workbook == null ||
                            package.Workbook.Worksheets.Count == 0
                        )
                        {
                            throw new Exception(
                                "The uploaded Excel workbook does not contain any worksheets."
                            );
                        }

                        /*
                         * Locate the BOQ sheet by name first.
                         * If an older RFQ does not use the BOQ name,
                         * use the first worksheet as a fallback.
                         */
                        ExcelWorksheet boqWorksheet =
                            package.Workbook.Worksheets
                                .FirstOrDefault(sheet =>
                                    string.Equals(
                                        sheet.Name.Trim(),
                                        "BOQ",
                                        StringComparison.OrdinalIgnoreCase
                                    )
                                )
                            ??
                            package.Workbook.Worksheets
                                .FirstOrDefault();

                        if (
                            boqWorksheet == null ||
                            boqWorksheet.Dimension == null
                        )
                        {
                            throw new Exception(
                                "The BOQ worksheet is empty or unavailable."
                            );
                        }

                        double effectiveExchangeRate =
                            ExchRate > 0
                                ? ExchRate
                                : 1;

                        /*
                         * Import prices from the BOQ worksheet.
                         */
                        if (byBoq == 1)
                        {
                            ret =
                                ImportBoqLevelPrices(
                                    context,
                                    boqWorksheet,
                                    revId,
                                    effectiveExchangeRate,
                                    addedItem
                                )
                                && ret;
                        }
                        else
                        {
                            /*
                             * Any value other than 1 is treated as
                             * resource-based RFQ import.
                             */
                            ret =
                                ImportResourceLevelPrices(
                                    context,
                                    boqWorksheet,
                                    revId,
                                    effectiveExchangeRate,
                                    addedItem
                                )
                                && ret;
                        }

                        /*
                         * Save revision-price changes before importing
                         * the condition responses.
                         */
                        context.SaveChanges();

                        /*
                         * Import Commercial Conditions for both:
                         * byBoq = 1 and resource-based import.
                         */
                        ExcelWorksheet commercialWorksheet =
                            FindWorksheet(
                                package,
                                "Commercial Conditions"
                            );

                        if (
                            commercialWorksheet != null &&
                            commercialWorksheet.Dimension != null
                        )
                        {
                            ret =
                                ImportCommercialConditionReplies(
                                    context,
                                    commercialWorksheet,
                                    revId
                                )
                                && ret;
                        }

                        /*
                         * Import Technical Conditions for both:
                         * byBoq = 1 and resource-based import.
                         */
                        ExcelWorksheet technicalWorksheet =
                            FindWorksheet(
                                package,
                                "Technical Conditions"
                            );

                        if (
                            technicalWorksheet != null &&
                            technicalWorksheet.Dimension != null
                        )
                        {
                            ret =
                                ImportTechnicalConditionReplies(
                                    context,
                                    technicalWorksheet,
                                    revId
                                )
                                && ret;
                        }

                        context.SaveChanges();
                    }

                    transaction.Commit();

                    return ret;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();

                    Console.WriteLine(
                        "ImportRevisionDetail error: " +
                        ex.Message
                    );

                    if (ex.InnerException != null)
                    {
                        Console.WriteLine(
                            "ImportRevisionDetail inner error: " +
                            ex.InnerException.Message
                        );
                    }

                    return false;
                }
            }
        }


        private bool ImportBoqLevelPrices(
    AccDbContext context,
    ExcelWorksheet worksheet,
    int revId,
    double exchangeRate,
    byte addedItem)
        {
            bool success = true;

            int firstDataRow = GetFirstDataRow(worksheet, "BOQ");

            int rowCount =
                worksheet.Dimension.End.Row;

            for (
                int row = firstDataRow;
                row <= rowCount;
                row++
            )
            {
                try
                {
                    /*
                     * BOQ RFQ structure:
                     *
                     * B = BOQ Item
                     * D = BOQ Description
                     * E = Unit
                     * F = Quantity
                     * G = Unit Price
                     * H = Total Price
                     * I = Comments
                     */
                    string boqItem =
                        GetExcelText(
                            worksheet.Cells[row, 2]
                        );

                    double quantity =
                        GetExcelDouble(
                            worksheet.Cells[row, 6]
                        );

                    if (
                        string.IsNullOrWhiteSpace(boqItem) ||
                        quantity <= 0
                    )
                    {
                        continue;
                    }

                    double originalUnitPrice =
                        GetExcelDouble(
                            worksheet.Cells[row, 7]
                        );

                    double originalTotalPrice =
                        GetExcelDouble(
                            worksheet.Cells[row, 8]
                        );

                    string comments =
                        GetExcelText(
                            worksheet.Cells[row, 9]
                        );

                    if (
                        originalTotalPrice == 0 &&
                        originalUnitPrice != 0
                    )
                    {
                        originalTotalPrice =
                            quantity *
                            originalUnitPrice;
                    }

                    double convertedUnitPrice =
                        Math.Round(
                            originalUnitPrice *
                            exchangeRate,
                            3
                        );

                    double convertedTotalPrice =
                        Math.Round(
                            originalTotalPrice *
                            exchangeRate,
                            3
                        );

                    byte missedPrice =
                        originalUnitPrice <= 0
                            ? (byte)1
                            : (byte)0;

                    const string resourceSeq =
                        "0";

                    /*
                     * Update the existing revision detail.
                     * Insert only if the revision did not contain the row.
                     */
                    TblRevisionDetail revisionDetail =
                        context
                            .TblRevisionDetails
                            .FirstOrDefault(item =>
                                item.RdRevisionId == revId &&
                                item.RdBoqItem == boqItem &&
                                item.RdResourceSeq == resourceSeq
                            );

                    if (revisionDetail == null)
                    {
                        revisionDetail =
                            new TblRevisionDetail
                            {
                                RdRevisionId =
                                    revId,

                                RdResourceSeq =
                                    resourceSeq,

                                RdBoqItem =
                                    boqItem
                            };

                        context
                            .TblRevisionDetails
                            .Add(revisionDetail);
                    }

                    revisionDetail.RdQty =
                        quantity;

                    revisionDetail.RdPrice =
                        convertedUnitPrice;

                    revisionDetail.RdPriceOrigCurrency =
                        Math.Round(
                            originalUnitPrice,
                            3
                        );

                    revisionDetail.RdComment =
                        comments;

                    revisionDetail.RdMissedPrice =
                        missedPrice;

                    revisionDetail.RdDiscount =
                        0;

                    revisionDetail.UnitPriceAfterDiscount =
                        convertedUnitPrice;

                    revisionDetail.TotalPrice =
                        convertedTotalPrice;

                    revisionDetail.IsAlternative =
                        false;

                    revisionDetail.IsNew =
                        false;

                    revisionDetail.RdAddedItem =
                        addedItem;
                }
                catch (Exception rowException)
                {
                    success = false;

                    Console.WriteLine(
                        "BOQ price import, row " +
                        row +
                        ": " +
                        rowException.Message
                    );
                }
            }

            return success;
        }

        private bool ImportResourceLevelPrices(
    AccDbContext context,
    ExcelWorksheet worksheet,
    int revId,
    double exchangeRate,
    byte addedItem)
        {
            bool success = true;

            int firstDataRow =
                GetFirstDataRow(
                    worksheet,
                    "RESOURCE"
                );

            int rowCount =
                worksheet.Dimension.End.Row;

            /*
             * Load the revision resources once.
             * This avoids one revision-detail query for every Excel row.
             */
            List<TblRevisionDetail> revisionDetails =
                context
                    .TblRevisionDetails
                    .Where(item =>
                        item.RdRevisionId == revId
                    )
                    .ToList();

            /*
             * Load the resource library once.
             */
            var resources =
                context
                    .TblResources
                    .Select(resource => new
                    {
                        resource.ResSeq,
                        resource.ResDescription
                    })
                    .ToList();

            for (
                int row = firstDataRow;
                row <= rowCount;
                row++
            )
            {
                try
                {
                    string resourceDescription =
                        GetExcelText(
                            worksheet.Cells[row, 3]
                        );

                    if (
                        string.IsNullOrWhiteSpace(
                            resourceDescription
                        )
                    )
                    {
                        continue;
                    }

                    string normalizedDescription =
                        NormalizeLookupText(
                            resourceDescription
                        );

                    /*
                     * Match Column C against TblResources.ResDescription.
                     */
                    var matchedResources =
                        resources
                            .Where(resource =>
                                NormalizeLookupText(
                                    resource.ResDescription
                                )
                                ==
                                normalizedDescription
                            )
                            .ToList();

                    if (matchedResources.Count == 0)
                    {
                        success = false;

                        Console.WriteLine(
                            "Resource import, row " +
                            row +
                            ": Resource was not found in TblResources: " +
                            resourceDescription
                        );

                        continue;
                    }

                    /*
                     * Do not silently select an arbitrary resource
                     * if duplicate descriptions exist.
                     */
                    if (matchedResources.Count > 1)
                    {
                        success = false;

                        Console.WriteLine(
                            "Resource import, row " +
                            row +
                            ": More than one resource has the description: " +
                            resourceDescription
                        );

                        continue;
                    }

                    string resourceSeq =
                        Convert.ToString(
                            matchedResources[0].ResSeq
                        );

                    TblRevisionDetail revisionDetail =
                        revisionDetails
                            .FirstOrDefault(item =>
                                string.Equals(
                                    Convert.ToString(
                                        item.RdResourceSeq
                                    ),
                                    resourceSeq,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            );

                    if (revisionDetail == null)
                    {
                        success = false;

                        Console.WriteLine(
                            "Resource import, row " +
                            row +
                            ": Revision detail was not found for ResSeq " +
                            resourceSeq +
                            ", description " +
                            resourceDescription
                        );

                        continue;
                    }

                    double resourceQuantity =
                        GetExcelDouble(
                            worksheet.Cells[row, 5]
                        );

                    double originalUnitPrice =
                        GetExcelDouble(
                            worksheet.Cells[row, 6]
                        );

                    double originalTotalPrice =
                        GetExcelDouble(
                            worksheet.Cells[row, 7]
                        );

                    string comments =
                        GetExcelText(
                            worksheet.Cells[row, 8]
                        );

                    if (
                        resourceQuantity <= 0 &&
                        revisionDetail.RdQty > 0
                    )
                    {
                        /*
                         * Preserve the existing revision quantity when
                         * the supplier did not return a quantity.
                         */
                        resourceQuantity =
                            Convert.ToDouble(
                                revisionDetail.RdQty
                            );
                    }

                    if (
                        originalTotalPrice == 0 &&
                        originalUnitPrice != 0 &&
                        resourceQuantity > 0
                    )
                    {
                        originalTotalPrice =
                            resourceQuantity *
                            originalUnitPrice;
                    }

                    /*
                     * The updated resource RFQ does not contain a discount
                     * column. The requested behavior is the same as byBoq:
                     * RdDiscount = 0.
                     */
                    double convertedUnitPrice =
                        Math.Round(
                            originalUnitPrice *
                            exchangeRate,
                            3
                        );

                    double convertedTotalPrice =
                        Math.Round(
                            originalTotalPrice *
                            exchangeRate,
                            3
                        );

                    byte missedPrice =
                        originalUnitPrice <= 0
                            ? (byte)1
                            : (byte)0;

                    revisionDetail.RdQty =
                        resourceQuantity;

                    revisionDetail.RdPrice =
                        convertedUnitPrice;

                    revisionDetail.RdPriceOrigCurrency =
                        Math.Round(
                            originalUnitPrice,
                            3
                        );

                    revisionDetail.RdComment =
                        comments;

                    revisionDetail.RdMissedPrice =
                        missedPrice;

                    revisionDetail.RdDiscount =
                        0;

                    revisionDetail.UnitPriceAfterDiscount =
                        convertedUnitPrice;

                    revisionDetail.TotalPrice =
                        convertedTotalPrice;

                    revisionDetail.IsAlternative =
                        false;

                    revisionDetail.IsNew =
                        false;

                    revisionDetail.RdAddedItem =
                        addedItem;
                }
                catch (Exception rowException)
                {
                    success = false;

                    Console.WriteLine(
                        "Resource price import, row " +
                        row +
                        ": " +
                        rowException.Message
                    );
                }
            }

            return success;
        }

        private bool ImportCommercialConditionReplies(    AccDbContext context,    ExcelWorksheet worksheet,    int revId)
        {
            bool success = true;

            int rowCount =
                worksheet.Dimension.End.Row;

            /*
             * Load the MasterProjects condition library.
             */
            var conditionLibrary =
                _mdbContext
                    .TblComConds
                    .Select(condition => new
                    {
                        condition.CmSeq,
                        condition.CmDescription
                    })
                    .ToList();

            /*
             * Load revision replies once.
             */
            List<TblSuppComCondReply> revisionReplies =
                context
                    .TblSuppComCondReplies
                    .Where(reply =>
                        reply.CdRevisionId == revId
                    )
                    .ToList();

            /*
             * Row 1 contains:
             * A Condition
             * B ACC Condition
             * C Supplier Condition
             */
            for (
                int row = 2;
                row <= rowCount;
                row++
            )
            {
                try
                {
                    string conditionDescription =
                        GetExcelText(
                            worksheet.Cells[row, 1]
                        );

                    string supplierReply =
                        GetExcelText(
                            worksheet.Cells[row, 3]
                        );

                    if (
                        string.IsNullOrWhiteSpace(
                            conditionDescription
                        )
                    )
                    {
                        continue;
                    }

                    string normalizedDescription =
                        NormalizeLookupText(
                            conditionDescription
                        );

                    var matchingConditions =
                        conditionLibrary
                            .Where(condition =>
                                NormalizeLookupText(
                                    condition.CmDescription
                                )
                                ==
                                normalizedDescription
                            )
                            .ToList();

                    if (matchingConditions.Count == 0)
                    {
                        success = false;

                        Console.WriteLine(
                            "Commercial Conditions, row " +
                            row +
                            ": Condition was not found in MasterProjects.dbo.tblComCond: " +
                            conditionDescription
                        );

                        continue;
                    }

                    if (matchingConditions.Count > 1)
                    {
                        success = false;

                        Console.WriteLine(
                            "Commercial Conditions, row " +
                            row +
                            ": Duplicate condition descriptions exist in tblComCond: " +
                            conditionDescription
                        );

                        continue;
                    }

                    int conditionId =
                        Convert.ToInt32(
                            matchingConditions[0].CmSeq
                        );

                    TblSuppComCondReply reply =
                        revisionReplies
                            .FirstOrDefault(item =>
                                item.CdComConId ==
                                    conditionId
                            );

                    if (reply == null)
                    {
                        success = false;

                        Console.WriteLine(
                            "Commercial Conditions, row " +
                            row +
                            ": tblSuppComCondReply was not found for Revision ID " +
                            revId +
                            " and Condition ID " +
                            conditionId
                        );

                        continue;
                    }

                    /*
                     * Update supplier response from Column C.
                     */
                    reply.CdSuppReply =
                        supplierReply;
                }
                catch (Exception rowException)
                {
                    success = false;

                    Console.WriteLine(
                        "Commercial Conditions, row " +
                        row +
                        ": " +
                        rowException.Message
                    );
                }
            }

            return success;
        }

        private bool ImportTechnicalConditionReplies(    AccDbContext context,    ExcelWorksheet worksheet,    int revId)
        {
            bool success = true;

            int rowCount =
                worksheet.Dimension.End.Row;

            /*
             * Load conditions for the current sheet by description.
             *
             * If the same Technical Condition description can exist
             * in multiple packages, the current code detects it as
             * ambiguous rather than updating the wrong record.
             */
            var conditionLibrary =
                _mdbContext
                    .TblTechConds
                    .Select(condition => new
                    {
                        condition.TcSeq,
                        condition.TcDescription
                    })
                    .ToList();

            List<TblSuppTechCondReply> revisionReplies =
                context
                    .TblSuppTechCondReplies
                    .Where(reply =>
                        reply.TcRevisionId == revId
                    )
                    .ToList();

            /*
             * Row 1 contains:
             * A Condition
             * B ACC Condition
             * C Supplier Condition
             */
            for (
                int row = 2;
                row <= rowCount;
                row++
            )
            {
                try
                {
                    string conditionDescription =
                        GetExcelText(
                            worksheet.Cells[row, 1]
                        );

                    string supplierReply =
                        GetExcelText(
                            worksheet.Cells[row, 3]
                        );

                    if (
                        string.IsNullOrWhiteSpace(
                            conditionDescription
                        )
                    )
                    {
                        continue;
                    }

                    string normalizedDescription =
                        NormalizeLookupText(
                            conditionDescription
                        );

                    var matchingConditions =
                        conditionLibrary
                            .Where(condition =>
                                NormalizeLookupText(
                                    condition.TcDescription
                                )
                                ==
                                normalizedDescription
                            )
                            .ToList();

                    if (matchingConditions.Count == 0)
                    {
                        success = false;

                        Console.WriteLine(
                            "Technical Conditions, row " +
                            row +
                            ": Condition was not found in MasterProjects.dbo.tblTechCond: " +
                            conditionDescription
                        );

                        continue;
                    }

                    if (matchingConditions.Count > 1)
                    {
                        success = false;

                        Console.WriteLine(
                            "Technical Conditions, row " +
                            row +
                            ": Duplicate technical-condition descriptions exist: " +
                            conditionDescription
                        );

                        continue;
                    }

                    int conditionId =
                        Convert.ToInt32(
                            matchingConditions[0].TcSeq
                        );

                    TblSuppTechCondReply reply =
                        revisionReplies
                            .FirstOrDefault(item =>
                                item.TcTechConId ==
                                    conditionId
                            );

                    if (reply == null)
                    {
                        success = false;

                        Console.WriteLine(
                            "Technical Conditions, row " +
                            row +
                            ": tblSuppTechCondReply was not found for Revision ID " +
                            revId +
                            " and Condition ID " +
                            conditionId
                        );

                        continue;
                    }

                    /*
                     * Update supplier response from Column C.
                     */
                    reply.TcSuppReply =
                        supplierReply;
                }
                catch (Exception rowException)
                {
                    success = false;

                    Console.WriteLine(
                        "Technical Conditions, row " +
                        row +
                        ": " +
                        rowException.Message
                    );
                }
            }

            return success;
        }

        private static ExcelWorksheet FindWorksheet(    ExcelPackage package,    string expectedName)
        {
            if (
                package == null ||
                package.Workbook == null ||
                package.Workbook.Worksheets.Count == 0
            )
            {
                return null;
            }

            string normalizedExpectedName =
                NormalizeLookupText(
                    expectedName
                );

            return package
                .Workbook
                .Worksheets
                .FirstOrDefault(sheet =>
                    NormalizeLookupText(
                        sheet.Name
                    )
                    ==
                    normalizedExpectedName
                );
        }

        private static int GetFirstDataRow(
    ExcelWorksheet worksheet,
    string importType)
        {
            if (
                worksheet == null ||
                worksheet.Dimension == null
            )
            {
                return 2;
            }

            int lastRow =
                worksheet.Dimension.End.Row;

            if (
                string.Equals(
                    importType,
                    "RESOURCE",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                for (
                    int row = 2;
                    row <= lastRow;
                    row++
                )
                {
                    string resourceDescription =
                        GetExcelText(
                            worksheet.Cells[row, 3]
                        );

                    if (
                        !string.IsNullOrWhiteSpace(
                            resourceDescription
                        )
                    )
                    {
                        return row;
                    }
                }
            }
            else
            {
                for (
                    int row = 2;
                    row <= lastRow;
                    row++
                )
                {
                    string boqItem =
                        GetExcelText(
                            worksheet.Cells[row, 2]
                        );

                    if (
                        !string.IsNullOrWhiteSpace(
                            boqItem
                        )
                    )
                    {
                        return row;
                    }
                }
            }

            return 2;
        }

        private static string NormalizeLookupText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string normalized =
                value
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Replace("\t", " ")
                    .Trim();

            while (normalized.Contains("  "))
            {
                normalized =
                    normalized.Replace(
                        "  ",
                        " "
                    );
            }

            return normalized.ToUpperInvariant();
        }


        //private bool ImportRevisionDetail(int revId, IFormFile ExcelFile, byte byBoq, double ExchRate, double disc, byte addedItem, string CostConn)
        //{
        //    if (ExcelFile == null || ExcelFile.Length <= 0)
        //    {
        //        return false;
        //    }

        //    bool ret = true;

        //    using (AccDbContext _context = new AccDbContext(CostConn))
        //    using (var transaction = _context.Database.BeginTransaction())
        //    {
        //        try
        //        {
        //            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        //            using (Stream stream = ExcelFile.OpenReadStream())
        //            using (ExcelPackage package = new ExcelPackage(stream))
        //            {
        //                ExcelWorksheet worksheet =
        //                    package.Workbook.Worksheets.FirstOrDefault();

        //                if (worksheet == null || worksheet.Dimension == null)
        //                {
        //                    return false;
        //                }

        //                int rowCount = worksheet.Dimension.End.Row;

        //                string oldBoqRef = string.Empty;

        //                double exchangeRate =
        //                    ExchRate > 0 ? ExchRate : 1;

        //                /*
        //                 * Attached BOQ supplier Excel structure:
        //                 *
        //                 * Column B = BOQ Item
        //                 * Column D = Bill Description
        //                 * Column E = Unit
        //                 * Column F = Quantity
        //                 * Column G = Unit Price
        //                 * Column H = Total Price
        //                 * Column I = Comments
        //                 *
        //                 * Resource-level old format:
        //                 *
        //                 * Column G  = Resource Code
        //                 * Column J  = Resource Quantity
        //                 * Column K  = Unit Price
        //                 * Column L  = Discount
        //                 * Column O  = Comment
        //                 */

        //                for (int row = 2; row <= rowCount; row++)
        //                {
        //                    try
        //                    {
        //                        string boqRef =
        //                            GetExcelText(
        //                                worksheet.Cells[row, 2]
        //                            );

        //                        if (
        //                            byBoq != 1 &&
        //                            string.IsNullOrWhiteSpace(boqRef) &&
        //                            !string.IsNullOrWhiteSpace(oldBoqRef)
        //                        )
        //                        {
        //                            boqRef = oldBoqRef;
        //                        }

        //                        string boqDescription =
        //                            GetExcelText(
        //                                worksheet.Cells[row, 4]
        //                            );

        //                        double boqQty =
        //                            GetExcelDouble(
        //                                worksheet.Cells[row, 6]
        //                            );

        //                        /*
        //                         * Skip headings and blank rows.
        //                         *
        //                         * A valid RFQ price row must contain:
        //                         * 1. BOQ item
        //                         * 2. Quantity
        //                         *
        //                         * Description is not mandatory because some supplier
        //                         * formats may leave it blank while BOQ Item is present.
        //                         */
        //                        if (
        //                            string.IsNullOrWhiteSpace(boqRef) ||
        //                            boqQty <= 0
        //                        )
        //                        {
        //                            continue;
        //                        }

        //                        if (byBoq == 1)
        //                        {
        //                            /*
        //                             * BOQ-level supplier quotation import.
        //                             *
        //                             * G = Unit Price
        //                             * H = Total Price
        //                             * I = Comments
        //                             */

        //                            double unitPriceOriginal =
        //                                GetExcelDouble(
        //                                    worksheet.Cells[row, 7]
        //                                );

        //                            double totalPriceOriginal =
        //                                GetExcelDouble(
        //                                    worksheet.Cells[row, 8]
        //                                );

        //                            string comments =
        //                                GetExcelText(
        //                                    worksheet.Cells[row, 9]
        //                                );

        //                            /*
        //                             * If the supplier left Total Price empty,
        //                             * derive it from Quantity x Unit Price.
        //                             */
        //                            if (
        //                                totalPriceOriginal == 0 &&
        //                                unitPriceOriginal != 0 &&
        //                                boqQty > 0
        //                            )
        //                            {
        //                                totalPriceOriginal =
        //                                    boqQty * unitPriceOriginal;
        //                            }

        //                            double convertedUnitPrice =
        //                                Math.Round(
        //                                    unitPriceOriginal * exchangeRate,
        //                                    3
        //                                );

        //                            double convertedTotalPrice =
        //                                Math.Round(
        //                                    totalPriceOriginal * exchangeRate,
        //                                    3
        //                                );

        //                            byte missedPrice =
        //                                unitPriceOriginal <= 0
        //                                    ? (byte)1
        //                                    : (byte)0;

        //                            string resourceSeq = "0";

        //                            /*
        //                             * Update existing revision row instead of
        //                             * inserting another duplicate row.
        //                             */
        //                            TblRevisionDetail revisionDetail =
        //                                _context.TblRevisionDetails
        //                                    .FirstOrDefault(
        //                                        item =>
        //                                            item.RdRevisionId == revId &&
        //                                            item.RdBoqItem == boqRef &&
        //                                            item.RdResourceSeq == resourceSeq
        //                                    );

        //                            if (revisionDetail == null)
        //                            {
        //                                revisionDetail =
        //                                    new TblRevisionDetail
        //                                    {
        //                                        RdRevisionId = revId,
        //                                        RdResourceSeq = resourceSeq,
        //                                        RdBoqItem = boqRef
        //                                    };

        //                                _context.TblRevisionDetails.Add(
        //                                    revisionDetail
        //                                );
        //                            }

        //                            revisionDetail.RdQty =
        //                                boqQty;

        //                            revisionDetail.RdPrice =
        //                                convertedUnitPrice;

        //                            revisionDetail.RdPriceOrigCurrency =
        //                                Math.Round(
        //                                    unitPriceOriginal,
        //                                    3
        //                                );

        //                            revisionDetail.RdComment =
        //                                comments;

        //                            revisionDetail.RdMissedPrice =
        //                                missedPrice;

        //                            revisionDetail.RdDiscount =
        //                                0;

        //                            revisionDetail.UnitPriceAfterDiscount =
        //                                convertedUnitPrice;

        //                            revisionDetail.TotalPrice =
        //                                convertedTotalPrice;

        //                            revisionDetail.IsAlternative =
        //                                false;

        //                            revisionDetail.IsNew =
        //                                false;

        //                            revisionDetail.RdAddedItem =
        //                                addedItem;

        //                            oldBoqRef = boqRef;
        //                        }
        //                        else
        //                        {
        //                            /*
        //                             * Existing resource-level import format.
        //                             */

        //                            string resourceCode =
        //                                GetExcelText(
        //                                    worksheet.Cells[row, 7]
        //                                );

        //                            double resourceQty =
        //                                GetExcelDouble(
        //                                    worksheet.Cells[row, 10]
        //                                );

        //                            double unitPriceOriginal =
        //                                GetExcelDouble(
        //                                    worksheet.Cells[row, 11]
        //                                );

        //                            double rowDiscount =
        //                                disc > 0
        //                                    ? disc
        //                                    : GetExcelDouble(
        //                                        worksheet.Cells[row, 12]
        //                                    );

        //                            string comments =
        //                                GetExcelText(
        //                                    worksheet.Cells[row, 15]
        //                                );

        //                            string boqItem =
        //                                string.IsNullOrWhiteSpace(boqRef)
        //                                    ? oldBoqRef
        //                                    : boqRef;

        //                            if (
        //                                string.IsNullOrWhiteSpace(boqItem) ||
        //                                string.IsNullOrWhiteSpace(resourceCode) ||
        //                                resourceQty <= 0
        //                            )
        //                            {
        //                                continue;
        //                            }

        //                            string resourceSeq = "0";

        //                            var boqResource =
        //                                (
        //                                    from boq in _context.TblBoqVds
        //                                    join originalBoq
        //                                        in _context.TblOriginalBoqVds
        //                                        on boq.BoqItem
        //                                        equals originalBoq.ItemO
        //                                    where
        //                                        boq.BoqItem == boqItem &&
        //                                        boq.BoqPackage == resourceCode
        //                                    select boq
        //                                )
        //                                .FirstOrDefault();

        //                            if (
        //                                boqResource != null &&
        //                                !string.IsNullOrWhiteSpace(
        //                                    boqResource.BoqResSeq
        //                                )
        //                            )
        //                            {
        //                                resourceSeq =
        //                                    boqResource.BoqResSeq;
        //                            }

        //                            byte missedPrice =
        //                                unitPriceOriginal <= 0 &&
        //                                resourceSeq != "0"
        //                                    ? (byte)1
        //                                    : (byte)0;

        //                            double convertedUnitPrice =
        //                                Math.Round(
        //                                    unitPriceOriginal * exchangeRate,
        //                                    3
        //                                );

        //                            /*
        //                             * UnitPriceAfterDiscount:
        //                             * The imported price is reduced by the
        //                             * applicable percentage discount.
        //                             */
        //                            double unitPriceAfterDiscountOriginal =
        //                                unitPriceOriginal;

        //                            if (rowDiscount > 0)
        //                            {
        //                                unitPriceAfterDiscountOriginal =
        //                                    unitPriceOriginal -
        //                                    (
        //                                        unitPriceOriginal *
        //                                        rowDiscount /
        //                                        100
        //                                    );
        //                            }

        //                            double convertedUnitPriceAfterDiscount =
        //                                Math.Round(
        //                                    unitPriceAfterDiscountOriginal *
        //                                    exchangeRate,
        //                                    3
        //                                );

        //                            double convertedTotalPrice =
        //                                Math.Round(
        //                                    resourceQty *
        //                                    convertedUnitPriceAfterDiscount,
        //                                    3
        //                                );

        //                            TblRevisionDetail revisionDetail =
        //                                _context.TblRevisionDetails
        //                                    .FirstOrDefault(
        //                                        item =>
        //                                            item.RdRevisionId == revId &&
        //                                            item.RdBoqItem == boqItem &&
        //                                            item.RdResourceSeq ==
        //                                                resourceSeq
        //                                    );

        //                            if (revisionDetail == null)
        //                            {
        //                                revisionDetail =
        //                                    new TblRevisionDetail
        //                                    {
        //                                        RdRevisionId = revId,
        //                                        RdResourceSeq = resourceSeq,
        //                                        RdBoqItem = boqItem
        //                                    };

        //                                _context.TblRevisionDetails.Add(
        //                                    revisionDetail
        //                                );
        //                            }

        //                            revisionDetail.RdQty =
        //                                resourceQty;

        //                            revisionDetail.RdPrice =
        //                                convertedUnitPrice;

        //                            revisionDetail.RdPriceOrigCurrency =
        //                                Math.Round(
        //                                    unitPriceOriginal,
        //                                    3
        //                                );

        //                            revisionDetail.RdComment =
        //                                comments;

        //                            revisionDetail.RdMissedPrice =
        //                                missedPrice;

        //                            revisionDetail.RdDiscount =
        //                                rowDiscount;

        //                            revisionDetail.UnitPriceAfterDiscount =
        //                                convertedUnitPriceAfterDiscount;

        //                            revisionDetail.TotalPrice =
        //                                convertedTotalPrice;

        //                            revisionDetail.IsAlternative =
        //                                false;

        //                            revisionDetail.IsNew =
        //                                false;

        //                            revisionDetail.RdAddedItem =
        //                                addedItem;

        //                            oldBoqRef = boqItem;
        //                        }
        //                    }
        //                    catch (Exception rowException)
        //                    {
        //                        ret = false;

        //                        Console.WriteLine(
        //                            "ImportRevisionDetail row " +
        //                            row +
        //                            " error: " +
        //                            rowException.Message
        //                        );
        //                    }
        //                }
        //            }

        //            _context.SaveChanges();

        //            transaction.Commit();
        //        }
        //        catch (Exception ex)
        //        {
        //            transaction.Rollback();

        //            ret = false;

        //            Console.WriteLine(
        //                "ImportRevisionDetail error: " +
        //                ex.Message
        //            );

        //            if (ex.InnerException != null)
        //            {
        //                Console.WriteLine(
        //                    "ImportRevisionDetail inner error: " +
        //                    ex.InnerException.Message
        //                );
        //            }
        //        }
        //    }

        //    return ret;
        //}

        private static string GetExcelText(ExcelRange cell)
        {
            if (cell == null || cell.Value == null)
            {
                return string.Empty;
            }

            return cell.Text == null
                ? string.Empty
                : cell.Text.Trim();
        }

        private static double GetExcelDouble(ExcelRange cell)
        {
            if (cell == null || cell.Value == null)
            {
                return 0;
            }

            double value;

            if (
                double.TryParse(
                    Convert.ToString(
                        cell.Value,
                        System.Globalization.CultureInfo.InvariantCulture
                    ),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out value
                )
            )
            {
                return value;
            }

            /*
             * Try the displayed Excel text using the current culture.
             */
            if (
                double.TryParse(
                    cell.Text,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.CurrentCulture,
                    out value
                )
            )
            {
                return value;
            }

            /*
             * Last attempt for values containing comma separators.
             */
            string cleanedValue =
                (cell.Text ?? string.Empty)
                    .Replace(",", string.Empty)
                    .Trim();

            if (
                double.TryParse(
                    cleanedValue,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out value
                )
            )
            {
                return value;
            }

            return 0;
        }

        //private bool ImportRevisionDetail(int revId, IFormFile ExcelFile, byte byBoq, double ExchRate, double disc, byte addedItem ,string CostConn)
        //{
        //    AccDbContext _context = new AccDbContext(CostConn);

        //    Boolean ret = true;

        //    if (ExcelFile?.Length > 0)
        //    {
        //        var stream = ExcelFile.OpenReadStream();
        //        List<TblRevisionDetail> LstRevDetails = new List<TblRevisionDetail>();
        //        List<TblMissingPrice> LstMissingPrice = new List<TblMissingPrice>();

        //        try
        //        {
        //            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        //            using (var package = new ExcelPackage(stream))
        //            {
        //                var worksheet = package.Workbook.Worksheets.First();
        //                var rowCount = worksheet.Dimension.Rows;

        //                //RemoveExistingMissing
        //                //_context.TblMissingPrices.RemoveRange(_context.TblMissingPrices.Where(c => c.RevisionId == revId));
        //                //_context.SaveChanges();
        //                string resComment, resCode = "", oldBoqRef = "";
        //                double resQty, Price,discount=0;

        //                if (disc > 0)
        //                    discount = disc;

        //                for (var row = 2; row <= rowCount; row++)
        //                {
        //                    try
        //                    {
        //                        string boqRef = worksheet.Cells[row, 2].Value == null ? "" : worksheet.Cells[row, 2].Value.ToString();

        //                        if ((byBoq != 1) & (oldBoqRef != "") & (boqRef == ""))
        //                            boqRef = oldBoqRef;

        //                        string boqDesc = worksheet.Cells[row, 4].Value == null ? "" : worksheet.Cells[row, 4].Value.ToString();
        //                        double boqQty = worksheet.Cells[row, 6].Value == null ? 0 : (double)worksheet.Cells[row, 6].Value;

        //                        if (byBoq == 1)
        //                        {
        //                            if (((boqRef != "") && (boqDesc != "") && (boqQty != 0)))
        //                            {
        //                                Price = (worksheet.Cells[row, 7].Value == null) ? 0 : (double)worksheet.Cells[row, 7].Value;
        //                                if (discount == 0)
        //                                    discount = 0;  /* (worksheet.Cells[row, 7].Value == null) ? 0 : (double)worksheet.Cells[row, 7].Value;*/
        //                                resComment = worksheet.Cells[row, 9].Value == null ? "" : worksheet.Cells[row, 9].Value.ToString();
        //                                resQty = boqQty;

        //                                byte missPrice = 0;
        //                                if (Price <= 0 && boqRef != "")
        //                                {
        //                                    missPrice = 1;
        //                                }

        //                                if ((boqRef != "") && (resQty > 0) && (Price >= 0))
        //                                {
        //                                    var revdtl = new TblRevisionDetail()
        //                                    {
        //                                        RdRevisionId = revId,
        //                                        RdResourceSeq = "0",
        //                                        RdBoqItem = boqRef,
        //                                        RdPrice = Math.Round(Price * (ExchRate > 0 ? ExchRate : 1),3),
        //                                        RdPriceOrigCurrency = Math.Round(Price, 3),
        //                                        RdQty = resQty,
        //                                        RdComment = resComment,                                                
        //                                        RdMissedPrice = missPrice,
        //                                        RdDiscount = discount,
        //                                        RdAddedItem= (byte?)(addedItem == null ? 0 : addedItem)
        //                                    };
        //                                    LstRevDetails.Add(revdtl);
        //                                }
        //                                oldBoqRef = boqRef;
        //                            }
        //                        }
        //                        else
        //                        {

        //                            if (((boqRef != "") && (boqDesc != "") && (boqQty != 0)) || ((oldBoqRef != "") && ((worksheet.Cells[row, 6].Value == null ? "" : worksheet.Cells[row, 6].Value.ToString()) != "")))
        //                            {
        //                                resQty = worksheet.Cells[row, 10].Value == null ? 0 : (double)worksheet.Cells[row, 10].Value;
        //                                Price = (worksheet.Cells[row, 11].Value == null) ? 0 : (double)worksheet.Cells[row, 11].Value;
        //                                if (discount == 0)
        //                                    discount = (worksheet.Cells[row, 12].Value == null) ? 0 : (double)worksheet.Cells[row, 12].Value;
        //                                resComment = worksheet.Cells[row, 15].Value == null ? "" : worksheet.Cells[row, 12].Value.ToString();

        //                                string resSeq = "0";
        //                                string boqItem = boqRef == "" ? oldBoqRef : boqRef;

        //                                resCode = worksheet.Cells[row, 7].Value == null ? "" : worksheet.Cells[row, 7].Value.ToString();

        //                                //var result = _context.TblBoqVds.SingleOrDefault(b => b.BoqItem == boqItem && b.BoqPackage == resCode);
        //                                var result = (from b in _context.TblBoqVds
        //                                             join o in _context.TblOriginalBoqVds on b.BoqItem equals o.ItemO
        //                                             where b.BoqItem == boqItem && b.BoqPackage == resCode
        //                                             select b).SingleOrDefault();

        //                                if (result != null)
        //                                    resSeq = result.BoqResSeq;

        //                                byte missPrice = 0;
        //                                //Insert missing prices
        //                                if (Price <= 0 && resSeq != "0")
        //                                {
        //                                    //var missPrice = new TblMissingPrice()
        //                                    //{
        //                                    //    RevisionId = revId,
        //                                    //    BoqResourceSeq = resSeq
        //                                    //};
        //                                    //LstMissingPrice.Add(missPrice);
        //                                    missPrice = 1;
        //                                }

        //                                if ((resCode != "") && (resQty > 0) && (Price >= 0))
        //                                {
        //                                    var revdtl = new TblRevisionDetail()
        //                                    {
        //                                        RdRevisionId = revId,
        //                                        RdResourceSeq = resSeq,
        //                                        RdBoqItem = boqRef,
        //                                        RdPrice = Math.Round( Price * (ExchRate > 0 ? ExchRate : 1),3),
        //                                        RdQty = resQty,
        //                                        RdComment = resComment,
        //                                        RdPriceOrigCurrency = Math.Round(Price,3),
        //                                        RdMissedPrice = missPrice,
        //                                        RdDiscount=discount,
        //                                        RdAddedItem = (byte?)(addedItem == null ? 0 : addedItem)
        //                                    };
        //                                    LstRevDetails.Add(revdtl);
        //                                }
        //                                oldBoqRef = boqRef != "" ? boqRef : oldBoqRef;
        //                            }
        //                        }
        //                    }
        //                    catch (Exception ex)
        //                    {
        //                        Console.WriteLine(ex.Message);
        //                    }
        //                }
        //            }

        //            //if (LstMissingPrice.Count()>0 )
        //            //{ 
        //            //    _context.AddRange(LstMissingPrice);
        //            //    ret = false;
        //            //}
        //            //else
        //            //{ 
        //            _context.AddRange(LstRevDetails);
        //            ret = true;
        //            //}

        //            _context.SaveChanges();
        //        }

        //        catch (Exception ex)
        //        {
        //            Console.WriteLine(ex.Message);
        //        }
        //    }

        //    return ret;
        //}

        public void UpdateTotalPrice(int revId, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var result = _context.TblSupplierPackageRevisions.SingleOrDefault(b => b.PrRevNo == 0 && b.PrRevId == revId);
            if (result != null)
            {
                var TotalPrice = (from b in _context.TblRevisionDetails
                                  where b.RdRevisionId == revId
                                  select b).Sum(e => (e.RdPrice * e.RdQty));

                result.PrTotPrice = (decimal)TotalPrice;
                _context.SaveChanges();
            }
        }


        public int GetMaxRevisionNumber(int PackageSupplierId,string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var query = _context.TblSupplierPackageRevisions.Where(x => x.PrPackSuppId == PackageSupplierId);
            var MaxRevisionNumber = query.Any() ? query.Max(x => x.PrRevNo) : -1;
            return (int)MaxRevisionNumber;
        }

        public bool AssignSupplierPackage(int packId, List<SupplierPercent> SupPercentList, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            foreach (var sup in SupPercentList)
            {
                var revisionDetails = (from a in _context.TblSupplierPackages
                                       join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                       join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                       where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                       select new AssignRevisionDetails
                                       {
                                           resourceID = c.RdResourceSeq,
                                           resourceQty = c.RdQty,
                                           price = c.RdPrice,
                                           assignpercent = sup.percent,
                                           assignQty = c.RdQty * (sup.percent / 100),
                                           assignPrice = c.RdPrice * c.RdQty * (sup.percent / 100),
                                           revisionId = b.PrRevId
                                       }).ToList();

                if (revisionDetails.Count > 0)
                {
                    foreach (var revDtl in revisionDetails)
                    {
                        UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                    }
                }
            }
            return true;
        }

        public bool AssignSupplierRessource(int packId, List<SupplierResrouces> supplierResList, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<AssignRevisionDetails> revisionDetails = new List<AssignRevisionDetails>();

            foreach (var sup in supplierResList)
            {
                if (isPercent)
                {
                    foreach (var supPerc in sup.supplierPercents)
                    {
                         revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               where (a.SpPackageId == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 && c.RdResourceSeq == sup.resourceID)

                                               select new AssignRevisionDetails
                                               {
                                                   resourceID = c.RdResourceSeq,
                                                   resourceQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = supPerc.percent,
                                                   assignQty = c.RdQty * (supPerc.percent / 100),
                                                   assignPrice = c.RdPrice * c.RdQty * (supPerc.percent / 100),
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency
                                               }).ToList();

                        if (revisionDetails.Count > 0)
                        {
                            foreach (var revDtl in revisionDetails)
                            {
                                UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                            }
                        }
                    }
                }
                else
                {
                    foreach (var supQty in sup.supplierQtys)
                    {
                        revisionDetails = (from a in _context.TblSupplierPackages
                                           join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                           join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                           where (a.SpPackageId == packId && a.SpSupplierId == supQty.supID && b.PrRevNo == 0 && c.RdResourceSeq == sup.resourceID)

                                           select new AssignRevisionDetails
                                           {
                                               resourceID = c.RdResourceSeq,
                                               resourceQty = c.RdQty,
                                               price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                               assignpercent = (supQty.qty/ c.RdQty ) *100,
                                               assignQty = supQty.qty,
                                               assignPrice = c.RdPrice * supQty.qty,
                                               revisionId = b.PrRevId,
                                               priceOrigCurrency = c.RdPriceOrigCurrency
                                           }).ToList();

                        if (revisionDetails.Count > 0)
                        {
                            foreach (var revDtl in revisionDetails)
                            {
                                UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                            }
                        }
                    }
                }                             
            }
            return true;
        }

        public bool AssignSupplierListRessourceList(int packId, AssignSuppliertRes item, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<AssignRevisionDetails> revisionDetails = new List<AssignRevisionDetails>();

            if (isPercent)
            {
                foreach (var sup in item.supplierPercentList)
                {
                    revisionDetails = (from a in _context.TblSupplierPackages
                                       join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                       join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                       where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                       select new AssignRevisionDetails
                                       {
                                           resourceID = c.RdResourceSeq,
                                           resourceQty = c.RdQty,
                                           price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                           assignpercent = sup.percent,
                                           assignQty = c.RdQty * (sup.percent / 100),
                                           assignPrice = c.RdPrice * c.RdQty * (sup.percent / 100),
                                           revisionId = b.PrRevId,
                                           priceOrigCurrency = c.RdPriceOrigCurrency
                                       }).ToList();

                    var filtered = revisionDetails.Where(x => item.supplierResItemList.Contains(item.supplierResItemList.Where(y => y.resId == x.resourceID).FirstOrDefault()));

                    foreach (var revDtl in filtered)
                    {
                        UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                    }
                }
            }
            else
            {
                foreach (var sup in item.supplierQtyList)
                {
                    revisionDetails = (from a in _context.TblSupplierPackages
                                       join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                       join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                       where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                       select new AssignRevisionDetails
                                       {
                                           resourceID = c.RdResourceSeq,
                                           resourceQty = c.RdQty,
                                           price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                           assignpercent = (sup.qty/ c.RdQty ) *100,
                                           assignQty =  sup.qty,
                                           assignPrice = c.RdPrice * sup.qty,
                                           revisionId = b.PrRevId,
                                           priceOrigCurrency = c.RdPriceOrigCurrency
                                       }).ToList();

                    var filtered = revisionDetails.Where(x => item.supplierResItemList.Contains(item.supplierResItemList.Where(y => y.resId == x.resourceID).FirstOrDefault()));

                    foreach (var revDtl in filtered)
                    {
                        UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                    }
                }
            }
                
            return true;
        }

        public bool AssignSupplierListBoqList(int packId, AssignSuppliertBoq item, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<AssignRevisionDetails> revisionDetails = new List<AssignRevisionDetails>();

            if (isPercent)
            {
                foreach (var sup in item.supplierPercentList)
                {
                    revisionDetails = (from a in _context.TblSupplierPackages
                                           join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                           join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                           where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                           select new AssignRevisionDetails
                                           {
                                               boqItem = c.RdBoqItem,
                                               boqQty = c.RdQty,
                                               price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                               assignpercent = sup.percent,
                                               assignQty = c.RdQty * (sup.percent / 100),
                                               assignPrice = c.RdPrice * c.RdQty * (sup.percent / 100),
                                               revisionId = b.PrRevId,
                                               priceOrigCurrency = c.RdPriceOrigCurrency,
                                               IsNewItem    =c.IsNew,
                                               IsAlternative=c.IsAlternative,
                                               NewItemId=Convert.ToString(c.NewItemId)
                                           }).ToList();

                    var filtered = revisionDetails.Where(x => item.supplierBoqItemList.Contains(item.supplierBoqItemList.Where(y => y.BoqItemID == ((x.IsNewItem == true) ? Convert.ToString(x.NewItemId) :  x.boqItem) ).FirstOrDefault()));

                    foreach (var revDtl in filtered)
                    {
                        UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                    }
                }
            }
            else
            {
                foreach (var sup in item.supplierQtyList)
                {
                    revisionDetails = (from a in _context.TblSupplierPackages
                                           join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                           join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                           where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                           select new AssignRevisionDetails
                                           {
                                               boqItem = c.RdBoqItem,
                                               boqQty = c.RdQty,
                                               price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                               assignpercent =( sup.qty / c.RdQty ) *100,
                                               assignQty =sup.qty,
                                               assignPrice = c.RdPrice * sup.qty,
                                               revisionId = b.PrRevId,
                                               priceOrigCurrency = c.RdPriceOrigCurrency
                                           }).ToList();

                    var filtered = revisionDetails.Where(x => item.supplierBoqItemList.Contains(item.supplierBoqItemList.Where(y => y.BoqItemID == x.boqItem).FirstOrDefault()));

                    foreach (var revDtl in filtered)
                    {
                        UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                    }
                }
            }
        
            return true;
        }

        public bool AssignSupplierGroup(int packId, bool byBoq, List<SupplierGroups> SupplierGroupList, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            if (!byBoq)
            {
                foreach (var sup in SupplierGroupList)
                {
                    if (isPercent)
                    {
                        foreach (var supPerc in sup.supplierPercents)
                        {
                            var revisionDetails = (from a in _context.TblSupplierPackages
                                                   join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                                   join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                   join boq in _context.TblBoqVds on c.RdResourceSeq equals boq.BoqResSeq
                                                   join o in _context.TblOriginalBoqVds on boq.BoqItem equals o.ItemO
                                                   where (a.SpPackageId == packId && boq.BoqScope == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 && boq.GroupId == sup.GroupId)

                                                   select new AssignRevisionDetails
                                                   {
                                                       resourceID = c.RdResourceSeq,
                                                       resourceQty = c.RdQty,
                                                       price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                       assignpercent = supPerc.percent,
                                                       assignQty = c.RdQty * (supPerc.percent / 100),
                                                       assignPrice = c.RdPrice * c.RdQty * (supPerc.percent / 100),
                                                       revisionId = b.PrRevId,
                                                       priceOrigCurrency = c.RdPriceOrigCurrency
                                                   }).ToList();

                            if (revisionDetails.Count > 0)
                            {
                                foreach (var revDtl in revisionDetails)
                                {
                                    UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                                }
                            }
                        }
                    }
                    else
                    {
                        foreach (var supPerc in sup.supplierQtys)
                        {
                            var revisionDetails = (from a in _context.TblSupplierPackages
                                                   join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                                   join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                   join boq in _context.TblBoqVds on c.RdResourceSeq equals boq.BoqResSeq
                                                   join o in _context.TblOriginalBoqVds on boq.BoqItem equals o.ItemO
                                                   where (a.SpPackageId == packId && boq.BoqScope == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 && boq.GroupId == sup.GroupId)

                                                   select new AssignRevisionDetails
                                                   {
                                                       resourceID = c.RdResourceSeq,
                                                       resourceQty = c.RdQty,
                                                       price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                       assignpercent = (supPerc.qty/ c.RdQty) * 100,
                                                       assignQty = supPerc.qty,
                                                       assignPrice = c.RdPrice * supPerc.qty,
                                                       revisionId = b.PrRevId,
                                                       priceOrigCurrency = c.RdPriceOrigCurrency
                                                   }).ToList();

                            if (revisionDetails.Count > 0)
                            {
                                foreach (var revDtl in revisionDetails)
                                {
                                    UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                                }
                            }
                        }
                    }

                }
            }
            else
            {
                foreach (var sup in SupplierGroupList)
                {
                    if (isPercent)
                    {
                        foreach (var supPerc in sup.supplierPercents)
                        {
                            var revisionDetails = (from a in _context.TblSupplierPackages
                                                   join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                                   join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                   join boq in _context.TblOriginalBoqVds on c.RdBoqItem equals boq.ItemO
                                                   where (a.SpPackageId == packId && boq.Scope == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 && boq.GroupId == sup.GroupId)

                                                   select new AssignRevisionDetails
                                                   {
                                                       boqItem = c.RdBoqItem,
                                                       boqQty = c.RdQty,
                                                       price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                       assignpercent = supPerc.percent,
                                                       assignQty = c.RdQty * (supPerc.percent / 100),
                                                       assignPrice = c.RdPrice * c.RdQty * (supPerc.percent / 100),
                                                       revisionId = b.PrRevId,
                                                       priceOrigCurrency = c.RdPriceOrigCurrency
                                                   }).ToList();

                            if (revisionDetails.Count > 0)
                            {
                                foreach (var revDtl in revisionDetails)
                                {
                                    UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                                }
                            }
                        }
                    }
                else
                {
                    foreach (var supPerc in sup.supplierQtys)
                        {
                            var revisionDetails = (from a in _context.TblSupplierPackages
                                                   join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                                   join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                   join boq in _context.TblOriginalBoqVds on c.RdBoqItem equals boq.ItemO
                                                   where (a.SpPackageId == packId && boq.Scope == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 && boq.GroupId == sup.GroupId)

                                                   select new AssignRevisionDetails
                                                   {
                                                       boqItem = c.RdBoqItem,
                                                       boqQty = c.RdQty,
                                                       price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                       assignpercent = (supPerc.qty/ c.RdQty) * 100,
                                                       assignQty = supPerc.qty,
                                                       assignPrice = c.RdPrice * supPerc.qty,
                                                       revisionId = b.PrRevId,
                                                       priceOrigCurrency = c.RdPriceOrigCurrency
                                                   }).ToList();

                            if (revisionDetails.Count > 0)
                            {
                                foreach (var revDtl in revisionDetails)
                                {
                                    UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                                }
                            }
                        }
                    }
                }
            }

            return true;
        }

        public bool AssignSupplierListGroupList(int packId, bool byBoq, AssignSupplierGroup item, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            if (byBoq)
            {
                if (isPercent)
                {
                    foreach (var sup in item.supplierPercentList)
                    {
                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               join boq in _context.TblOriginalBoqVds on c.RdBoqItem equals boq.ItemO
                                               where (a.SpPackageId == packId && boq.Scope == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                               select new AssignRevisionDetails
                                               {
                                                   boqItem = c.RdBoqItem,
                                                   boqQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = sup.percent,
                                                   assignQty = c.RdQty * (sup.percent / 100),
                                                   assignPrice = c.RdPrice * c.RdQty * (sup.percent / 100),
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency,
                                                   GroupId = boq.GroupId
                                               }).ToList();

                        var filtered = revisionDetails.Where(x => item.supplierGroupList.Contains(item.supplierGroupList.Where(y => y.Id == x.GroupId).FirstOrDefault()));

                        foreach (var revDtl in filtered)
                        {
                            UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                        }

                    }
                }
                else
                {
                    foreach (var sup in item.supplierQtyList)
                    {
                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               join boq in _context.TblOriginalBoqVds on c.RdBoqItem equals boq.ItemO
                                               where (a.SpPackageId == packId && boq.Scope == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                               select new AssignRevisionDetails
                                               {
                                                   boqItem = c.RdBoqItem,
                                                   boqQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = (sup.qty/ c.RdQty)*100,
                                                   assignQty = sup.qty ,
                                                   assignPrice = c.RdPrice * sup.qty,
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency,
                                                   GroupId = boq.GroupId
                                               }).ToList();

                        var filtered = revisionDetails.Where(x => item.supplierGroupList.Contains(item.supplierGroupList.Where(y => y.Id == x.GroupId).FirstOrDefault()));

                        foreach (var revDtl in filtered)
                        {
                            UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                        }

                    }
                }
            }
            else
            {
                if (isPercent)
                {
                    foreach (var sup in item.supplierPercentList)
                    {
                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               join boq in _context.TblBoqVds on c.RdResourceSeq equals boq.BoqResSeq
                                               join o in _context.TblOriginalBoqVds on boq.BoqItem equals o.ItemO
                                               where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                               select new AssignRevisionDetails
                                               {
                                                   resourceID = c.RdResourceSeq,
                                                   resourceQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = sup.percent,
                                                   assignQty = c.RdQty * (sup.percent / 100),
                                                   assignPrice = c.RdPrice * c.RdQty * (sup.percent / 100),
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency,
                                                   GroupId = boq.GroupId
                                               }).ToList();

                        var filtered = revisionDetails.Where(x => item.supplierGroupList.Contains(item.supplierGroupList.Where(y => y.Id == x.GroupId).FirstOrDefault()));

                        foreach (var revDtl in filtered)
                        {
                            UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                        }
                    }
                }
                else
                {
                    foreach (var sup in item.supplierQtyList)
                    {
                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               join boq in _context.TblBoqVds on c.RdResourceSeq equals boq.BoqResSeq
                                               join o in _context.TblOriginalBoqVds on boq.BoqItem equals o.ItemO
                                               where (a.SpPackageId == packId && a.SpSupplierId == sup.supID && b.PrRevNo == 0)

                                               select new AssignRevisionDetails
                                               {
                                                   resourceID = c.RdResourceSeq,
                                                   resourceQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = (sup.qty/ c.RdQty) * 100,
                                                   assignQty = sup.qty ,
                                                   assignPrice = c.RdPrice *  sup.qty  ,
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency,
                                                   GroupId = boq.GroupId
                                               }).ToList();

                        var filtered = revisionDetails.Where(x => item.supplierGroupList.Contains(item.supplierGroupList.Where(y => y.Id == x.GroupId).FirstOrDefault()));

                        foreach (var revDtl in filtered)
                        {
                            UpdateRevDtlAssignedQty(revDtl.revisionId, revDtl.resourceID, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                        }
                    }
                }
            }

            return true;
        }

        public bool AssignSupplierBOQ(int packId, List<SupplierBOQ> SupplierBOQList, bool isPercent, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            foreach (var sup in SupplierBOQList)
            {
                if (isPercent)
                {
                    foreach (var supPerc in sup.supplierPercents)
                    {
                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               where (a.SpPackageId == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 &&
                                               ((sup.IsNewItem == false && c.RdBoqItem == sup.BoqItemID) || (sup.IsNewItem == true && sup.BoqItemID == Convert.ToString(c.NewItemId))))                                     
                                               select new AssignRevisionDetails
                                               {
                                                   boqItem = c.RdBoqItem,
                                                   boqQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = supPerc.percent,
                                                   assignQty = c.RdQty * (supPerc.percent / 100),
                                                   assignPrice = c.RdPrice * c.RdQty * (supPerc.percent / 100),
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency
                                               }).ToList();

                        if (revisionDetails.Count > 0)
                        {
                            foreach (var revDtl in revisionDetails)
                            {
                                UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                            }
                        }
                    }
                }
                else
                {
                    foreach (var supPerc in sup.supplierQtys)
                    {
                        //int itm = int.Parse( sup.BoqItemID);

                        var revisionDetails = (from a in _context.TblSupplierPackages
                                               join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                               join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                               where (a.SpPackageId == packId && a.SpSupplierId == supPerc.supID && b.PrRevNo == 0 &&
                                               ((sup.IsNewItem == false && c.RdBoqItem == sup.BoqItemID) || (sup.IsNewItem == true && int.Parse(sup.BoqItemID) == c.NewItemId)))

                                               select new AssignRevisionDetails
                                               {
                                                   boqItem = c.RdBoqItem,
                                                   boqQty = c.RdQty,
                                                   price = c.RdPrice * (b.PrExchRate > 0 ? b.PrExchRate : 1),
                                                   assignpercent = (supPerc.qty/ c.RdQty)*100,
                                                   assignQty =  supPerc.qty ,
                                                   assignPrice = c.RdPrice *supPerc.qty ,
                                                   revisionId = b.PrRevId,
                                                   priceOrigCurrency = c.RdPriceOrigCurrency
                                               }).ToList();

                        if (revisionDetails.Count > 0)
                        {
                            foreach (var revDtl in revisionDetails)
                            {
                                UpdateRevDtlAssignedQtyBOQ(revDtl.revisionId, revDtl.boqItem, (double)revDtl.assignpercent, (double)revDtl.assignQty, (double)revDtl.assignPrice,CostConn);
                            }
                        }
                    }
                }
            }
            return true;
        }

        public void UpdateRevDtlAssignedQty(int revisionId, string resourceID, double assignpercent, double assignQty, double assignPrice,string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var result = _context.TblRevisionDetails.SingleOrDefault(b => b.RdRevisionId == revisionId && b.RdResourceSeq == resourceID);
            if (result != null)
            {
                result.RdAssignedPerc = assignpercent;
                result.RdAssignedQty = assignQty;
                result.RdAssignedPrice = assignPrice;
                _context.SaveChanges();
            }
        }

        public void UpdateRevDtlAssignedQtyBOQ(int revisionId, string boqItem, double assignpercent, double assignQty, double assignPrice, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var result = _context.TblRevisionDetails.SingleOrDefault(b => b.RdRevisionId == revisionId && b.RdBoqItem == boqItem);
            if (result != null)
            {
                result.RdAssignedPerc = assignpercent;
                result.RdAssignedQty = assignQty;
                result.RdAssignedPrice = assignPrice;
                _context.SaveChanges();
            }
        }

        public bool UpdateRevisionDetailsPriceByBoq(List<RevisionDetailsList> revisionDetailsList, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var usedCur = from cur in curList
                          join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency   
                          join c in revisionDetailsList on b.PrRevId equals c.RdRevisionId                        
                          group cur by cur.CurCode into g
                          select new LiveExchange
                          {
                              fromCurrency = g.Key
                          };

            foreach (var item in revisionDetailsList)
            {
                var result = _context.TblRevisionDetails.SingleOrDefault(b => b.RdRevisionId == item.RdRevisionId && b.RdBoqItem == item.RdBoqItem);
                if (result != null)
                {
                    result.RdPrice = item.RdPrice * GetExchange(usedCur.FirstOrDefault().fromCurrency, CostConn);
                    result.RdPriceOrigCurrency = item.RdPrice;
                    result.RdDiscount = item.RdDiscount;
                    result.RdMissedPriceReason = item.RdMissedPriceReason;
                }
            }
            _context.SaveChanges();
            return true;
        }

        public bool UpdateRevisionDetailsPrice(List<RevisionDetailsList> revisionDetailsList,string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var usedCur = from cur in curList
                          join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                          join c in revisionDetailsList on b.PrRevId equals c.RdRevisionId
                          group cur by cur.CurCode into g
                          select new LiveExchange
                          {
                              fromCurrency = g.Key
                          };

            foreach (var item in revisionDetailsList)
            {
                var result = _context.TblRevisionDetails.SingleOrDefault(b => b.RdRevisionId == item.RdRevisionId && b.RdResourceSeq == item.RdResourceSeq);
                if (result != null)
                {
                    result.RdPrice = item.RdPrice * GetExchange(usedCur.FirstOrDefault().fromCurrency, CostConn);
                    result.RdPriceOrigCurrency = item.RdPrice;
                    result.RdDiscount = item.RdDiscount;
                    result.RdMissedPriceReason=item.RdMissedPriceReason;
                }
            }
            _context.SaveChanges();
            return true;
        }

        public bool SendCompToManagement(TopManagementTemplateModel topManagementTemplate, List<IFormFile> attachments,  string UserName, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            string send = "";

            string[] emails = new string[topManagementTemplate.TopManagements.Count];
            if (topManagementTemplate.TopManagements.Count > 0)
            {
                int packId = topManagementTemplate.PackageId;
                for (int i = 0; i < topManagementTemplate.TopManagements.Count; i++)
                {
                    emails[i] = topManagementTemplate.TopManagements[i].Mail;
                }
                var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packId).FirstOrDefault();
                string PackageName = package.PkgeName;

                var p = _context.TblParameters.FirstOrDefault();
                //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
                //string ProjectName = proj.PrjName;
                string ProjectName = p.Project;

                //string excelName = $"{PackageName}-{ProjectName}.xlsx";

                //string path = @"C:\App\";

                //if (!Directory.Exists(path))
                //{
                //    Directory.CreateDirectory(path);
                //}
                //string FullPath = path + ExcelComparisonSheet;

                //if (File.Exists(FullPath))
                //    File.Delete(FullPath);

                //xlPackage.SaveAs(FullPath);


                //Send Email
                List<string> mylistTo = new List<string>();
                foreach (var email in emails)
                {
                    mylistTo.Add(email);
                }

 
                //BCC
                List<string> mylistBCC = new List<string>();
                //mylistBCC = null;
                //User user = new LogonRepository(mdbcontext, _pdbContext, _context, configuration).GetUser(UserName);
                User user = _logonRepository.GetUser(UserName);

                if (user.UsrEmail != "")
                    mylistBCC.Add(user.UsrEmail);
               

                string Subject = "Project: " + ProjectName + ", Package: " + PackageName;

                /*string MailBody;

                MailBody = "Dear Sir,";
                MailBody += Environment.NewLine;
                MailBody += Environment.NewLine;
                MailBody += "Please find attached Comparison sheet.";
                MailBody += Environment.NewLine;
                MailBody += Environment.NewLine;
                MailBody += Environment.NewLine;
                MailBody += Environment.NewLine;
                MailBody += "Best regards";*/

                List<string> mylistCC = new List<string>();
                //mylistCC = null;
                if (topManagementTemplate.ListCC != null)
                {
                    foreach (var mail in topManagementTemplate.ListCC)
                    {
                        mylistCC.Add(mail);
                    }
                }

                var AttachmentList = new List<string>();
                //AttachmentList = null;
                if (topManagementTemplate.ListAttach != null)
                {
                    foreach (var attach in topManagementTemplate.ListAttach)
                    {
                        AttachmentList.Add(attach);
                    }
                }

                string userSignature = (user.UsrEmailSignature == null) ? "" : user.UsrEmailSignature;
                if (userSignature != "")
                {
                    topManagementTemplate.Template += @"<br><br>";
                    topManagementTemplate.Template += userSignature;
                }

                Mail m = new Mail();
                var res = m.SendMail(mylistTo, mylistCC, mylistBCC, Subject, topManagementTemplate.Template, AttachmentList, false, attachments);

                send = "sent";
            }

            return (send == "sent");
        }
     
        private string getCurDesc(int id)
        {
            var cur = _mdbContext.TblCurrencies.Where(x=> x.CurId==id).FirstOrDefault();

            if (cur != null)
                return cur.CurDesc;
            else
                return "";
        }

        public List<C> GetComparisonSheet(int packageId, SearchInput input,int supId, string CostConn, string C)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            //IEnumerable<BoqRessourcesList> condQuery
            var condQueryItm = (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join c in _context.TblRevisionDetails on bb.PrRevId equals c.RdRevisionId
                                where a.SpPackageId == packageId && (c.IsNew == false || c.IsNew == null)
                                && (c.IsAlternative == false || c.IsAlternative == null) && bb.PrRevNo == 0
                                select new BoqRessourcesList
                                {
                                    BoqSeq = 0,
                                    BoqCtg = Convert.ToString(c.BoqCtg),
                                    BoqUnitMesure = Convert.ToString(c.BoqUnitMesure),
                                    BoqQty = (double)c.RdQty, //b.BoqQty,  //Final Qty
                                    BoqScopeQty = (double)c.RdQty,//Quotation Qty
                                    BoqUprice = (double)c.RdBudUnitPrice,
                                    BoqScope = packageId,
                                    ResSeq = Convert.ToString(c.RdResourceSeq),
                                    ResDescription = Convert.ToString(c.ResourceDescription),
                                    IsAlternative = false,
                                    IsNewItem = false,
                                    NewItemId = (int)c.NewItemId,
                                    NewItemResourceId = (int)c.NewItemResourceId,
                                    ParentItemO = Convert.ToString(c.ParentItemO),
                                    ParentResourceId = c.ParentResourceId,
                                    IsExcluded = (bool)c.IsExcluded,
                                    SupplierId = (int)a.SpSupplierId                                   
                                });


            if (input.BOQDiv.Length > 0) condQueryItm = condQueryItm.Where(w => input.BOQDiv.Contains(w.SectionO));
            if (!string.IsNullOrEmpty(input.BOQItem)) condQueryItm = condQueryItm.Where(w => w.ItemO.ToLower().Contains(input.BOQItem.ToLower()));
            if (!string.IsNullOrEmpty(input.BOQDesc)) condQueryItm = condQueryItm.Where(w => w.DescriptionO.ToLower().Contains(input.BOQDesc.ToLower()));
            if (!string.IsNullOrEmpty(input.SheetDesc)) condQueryItm = condQueryItm.Where(w => w.ObSheetDesc == input.SheetDesc);
            if (!string.IsNullOrEmpty(input.FromRow) && !string.IsNullOrEmpty(input.ToRow)) condQueryItm = condQueryItm.Where(w => w.RowNumber >= int.Parse(input.FromRow) && w.RowNumber <= int.Parse(input.ToRow));
            if (input.Package > 0) condQueryItm = condQueryItm.Where(w => w.ScopeO == input.Package);
            if (input.RESDiv.Length > 0) condQueryItm = condQueryItm.Where(w => input.RESDiv.Contains(w.BoqDiv));
            if (input.RESType.Length > 0) condQueryItm = condQueryItm.Where(w => input.RESType.Contains(w.BoqCtg));
            if (!string.IsNullOrEmpty(input.RESDesc)) condQueryItm = condQueryItm.Where(w => w.ResDescription.ToLower().Contains(input.RESDesc.ToLower()));

            var condQueryNew = (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join c in _context.TblRevisionDetails on bb.PrRevId equals c.RdRevisionId
                                join item in _context.NewItems on c.NewItemId equals item.Id
                                join newr in _context.NewItemResources on c.NewItemResourceId equals newr.Id
                                where a.SpPackageId == packageId && bb.PrRevNo == 0
                                select new BoqRessourcesList
                                {
                                    RowNumber = 0,
                                    SectionO = Convert.ToString(""),
                                    ItemO = Convert.ToString(item.Id),
                                    DescriptionO = Convert.ToString(item.ItemDescription),
                                    UnitO = Convert.ToString(item.UnitO),
                                    QtyO = (double)0,
                                    UnitRateO = (double)0,
                                    ScopeO = packageId,
                                    BoqSeq = (int)c.NewItemResourceId,
                                    BoqCtg = Convert.ToString(newr.ResourceType),
                                    BoqUnitMesure = Convert.ToString(newr.ResourceUnit),
                                    BoqQty = (double)c.RdQty,//Final Qty
                                    BoqScopeQty = (double)c.RdQty,//Quotation Qty
                                    BoqUprice = (double)c.RdPrice,
                                    BoqDiv = Convert.ToString(""),
                                    BoqPackage = Convert.ToString(""),
                                    BoqScope = packageId,
                                    ResSeq = Convert.ToString("0"),
                                    ResDescription = Convert.ToString(c.ResourceDescription),
                                    IsAlternative = false,
                                    IsNewItem = true,
                                    NewItemId = (int)c.NewItemId,
                                    NewItemResourceId = (int)c.NewItemResourceId,
                                    ParentItemO = Convert.ToString(c.ParentItemO),
                                    ParentResourceId = c.ParentResourceId,
                                    IsExcluded = (bool)c.IsExcluded,
                                    SupplierId = (int)a.SpSupplierId
                                }).ToList();

            var condQueryAlt = (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join c in _context.TblRevisionDetails on bb.PrRevId equals c.RdRevisionId
                                where (a.SpPackageId == packageId && bb.PrRevNo == 0 && c.IsAlternative == true)
                                select new BoqRessourcesList
                                {
                                    ScopeO = packageId,
                                    BoqSeq = 0,
                                    BoqCtg = Convert.ToString(""),
                                    BoqUnitMesure = Convert.ToString(""),
                                    BoqQty = (double)c.RdQty,//Final Qty
                                    BoqScopeQty = (double)c.RdQty,//Quotation Qty
                                    BoqUprice = (double)c.RdPrice,
                                    BoqDiv = Convert.ToString(""),
                                    BoqPackage = Convert.ToString(""),
                                    BoqScope = packageId,
                                    ResSeq = Convert.ToString("0"),
                                    ResDescription = Convert.ToString(c.ResourceDescription),
                                    IsAlternative = true,
                                    IsNewItem = false,
                                    NewItemId = (int)c.NewItemId,
                                    NewItemResourceId = (int)c.NewItemResourceId,
                                    ParentItemO = Convert.ToString(c.ParentItemO),
                                    ParentResourceId = c.ParentResourceId,
                                    IsExcluded = (bool)c.IsExcluded,
                                    SupplierId = (int)a.SpSupplierId
                                }).ToList();


            var condQuery = condQueryItm.ToList();

            foreach (var itm in condQueryNew)
                condQuery.Add(itm);
            foreach (var itm in condQueryAlt)
                condQuery.Add(itm);

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var usedCur = from cur in curList
                          join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                          join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                          where (a.SpPackageId == packageId && b.PrRevNo == 0)
                          group cur by cur.CurCode into g
                          select new LiveExchange
                          {
                              fromCurrency = g.Key
                          };

            var ExchNowList = (from cur in usedCur
                               select new LiveExchange
                               {
                                   fromCurrency = cur.fromCurrency,
                                   ExchRateNow = GetExchange(cur.fromCurrency, CostConn)
                               }).ToList();

            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetail;
            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetailAlt;
            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetailNew;

            var supList = (from b in _mdbContext.TblSuppliers
                           select b).ToList();

            PackageSupplierPriceRevDetail = (from cur in curList
                             join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                             join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                             join sup in supList on a.SpSupplierId equals sup.SupCode
                             where (a.SpPackageId == packageId && b.PrRevNo == 0 && (c.IsNew == false || c.IsNew == null)
                             && (c.IsAlternative == false || c.IsAlternative == null) && (supId == 0 || a.SpSupplierId == supId))
                             select new GroupingPackageSupplierPriceModel
                             {
                                 SupplierId = sup.SupCode,
                                 SupplierName = sup.SupName,
                                 LastRevisionDate = b.PrRevDate,
                                 AssignedPercentage = c.RdAssignedPerc,
                                 AssignedQty = c.RdAssignedQty,
                                 MissedPrice = c.RdMissedPrice,
                                 OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                 Qty = c.RdQty,
                                 UnitPrice = c.RdPrice,
                                 TotalPrice = (c.RdAssignedQty * c.RdPrice),
                                 ResourceDescription=c.ResourceDescription,
                                 BoqResourceId = c.RdResourceSeq,   //RdResourceSeq  = boqSeq from tblBoq_Vd
                                 OriginalCurrency = cur.CurCode,
                                 ExchRate = b.PrExchRate,
                                 ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                 byBoq= (byte)a.SpByBoq,
                                 BoqItemO=c.RdBoqItem,
                                 Discount = c.RdDiscount,
                                 UPriceAfterDiscount = Math.Round((double)(c.UnitPriceAfterDiscount==null ? 0 : c.UnitPriceAfterDiscount), 2),// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                 IsAlternative = false,
                                 IsNewItem = false,
                                 NewItemId = 0,
                                 NewItemResourceId = 0,
                                 ParentItemO = "",
                                 ParentResourceId ="0",
                                 IsExcluded = c.IsExcluded
                             }).ToList();

            //Get all Suppliers of this revision
            var supListRevision = PackageSupplierPriceRevDetail
            .GroupBy(x => new { x.SupplierId, x.SupplierName, x.LastRevisionDate })
            .Select(p => p.FirstOrDefault()).ToList()
            .Select(p => new Supplier
            {
                SupID = p.SupplierId,
                SupName = p.SupplierName,
                RevisionDate = p.LastRevisionDate
            }).ToList();

            //New Items
            PackageSupplierPriceRevDetailNew = (from cur in curList
                                                join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                                                join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                                                join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                join item in _context.NewItems on c.NewItemId equals item.Id
                                                join newr in _context.NewItemResources on c.NewItemResourceId equals newr.Id
                                                join sup in supList on a.SpSupplierId equals sup.SupCode
                                                where (a.SpPackageId == packageId && b.PrRevNo == 0 && c.IsNew == true)
                                                select new GroupingPackageSupplierPriceModel
                                                {
                                                    SupplierId = sup.SupCode,
                                                    SupplierName = sup.SupName,
                                                    LastRevisionDate = b.PrRevDate,
                                                    AssignedPercentage = c.RdAssignedPerc,
                                                    AssignedQty = c.RdAssignedQty,
                                                    MissedPrice = c.RdMissedPrice,
                                                    OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                                    Qty = c.RdQty,
                                                    UnitPrice = c.RdPrice,
                                                    TotalPrice = (c.RdAssignedQty * c.RdPrice),
                                                    ResourceDescription = c.ResourceDescription,
                                                    BoqResourceId = c.NewItemResourceId.ToString(),
                                                    OriginalCurrency = cur.CurCode,
                                                    ExchRate = b.PrExchRate,
                                                    ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                                    byBoq = (byte)a.SpByBoq,
                                                    BoqItemO = Convert.ToString(c.NewItemId),
                                                    Discount = c.RdDiscount,
                                                    UPriceAfterDiscount = Math.Round((double)(c.UnitPriceAfterDiscount), 2),// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                                    IsAlternative = false,
                                                    IsNewItem = c.IsNew,
                                                    NewItemId = c.NewItemId,
                                                    NewItemResourceId = c.NewItemResourceId,
                                                    ParentItemO = c.ParentItemO,
                                                    ParentResourceId = c.ParentResourceId,
                                                    IsExcluded = c.IsExcluded
                                                }).ToList();

            foreach (var sup in supListRevision.OrderBy(x => x.SupName))
            {
                foreach (var itm in PackageSupplierPriceRevDetailNew)
                {
                    GroupingPackageSupplierPriceModel packSupRevDt = new GroupingPackageSupplierPriceModel
                    {
                        RevisionId = itm.RevisionId,
                        SupplierId = sup.SupID,
                        SupplierName = sup.SupName,
                        LastRevisionDate = sup.RevisionDate,
                        AssignedPercentage = itm.AssignedPercentage,
                        AssignedQty = itm.AssignedQty,
                        MissedPrice = itm.MissedPrice,
                        OriginalCurrencyPrice = itm.OriginalCurrencyPrice,
                        Qty = itm.Qty,
                        UnitPrice = itm.UnitPrice,
                        TotalPrice = itm.TotalPrice,
                        ResourceDescription = itm.ResourceDescription,
                        BoqResourceId = itm.BoqResourceId,
                        OriginalCurrency = itm.OriginalCurrency,
                        ExchRate = itm.ExchRate,
                        ExchRateNow = itm.ExchRateNow,
                        byBoq = itm.byBoq,
                        BoqItemO = itm.BoqItemO,
                        Discount = itm.Discount,
                        UPriceAfterDiscount = itm.UPriceAfterDiscount,
                        IsAlternative = itm.IsAlternative,
                        IsNewItem = itm.IsNewItem,
                        NewItemId = itm.NewItemId,
                        NewItemResourceId = itm.NewItemResourceId,
                        ParentItemO = itm.ParentItemO,
                        ParentResourceId = itm.ParentResourceId,
                        isCreatedByThisSupplier = (itm.SupplierId == sup.SupID),
                        IsExcluded = itm.IsExcluded
                    };

                    PackageSupplierPriceRevDetail.Add(packSupRevDt);
                }
            }

            //Alternative Items
            PackageSupplierPriceRevDetailAlt = (from cur in curList
                                                join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                                                join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                                                join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                join sup in supList on a.SpSupplierId equals sup.SupCode
                                                where (a.SpPackageId == packageId && b.PrRevNo == 0 && c.IsAlternative == true)
                                                select new GroupingPackageSupplierPriceModel
                                                {
                                                    SupplierId = sup.SupCode,
                                                    SupplierName = sup.SupName,
                                                    LastRevisionDate = b.PrRevDate,
                                                    AssignedPercentage = c.RdAssignedPerc,
                                                    AssignedQty = c.RdAssignedQty,
                                                    MissedPrice = c.RdMissedPrice,
                                                    OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                                    Qty = c.RdQty,
                                                    UnitPrice = c.RdPrice,
                                                    TotalPrice = (c.RdAssignedQty * c.RdPrice),
                                                    ResourceDescription = c.ResourceDescription,
                                                    BoqResourceId =c.ParentResourceId.ToString(),
                                                    OriginalCurrency = cur.CurCode,
                                                    ExchRate = b.PrExchRate,
                                                    ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                                    byBoq = (byte)a.SpByBoq,
                                                    BoqItemO = c.RdBoqItem,
                                                    Discount = c.RdDiscount,
                                                    UPriceAfterDiscount = Math.Round((double)(c.UnitPriceAfterDiscount), 2),// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                                    IsAlternative =true,
                                                    IsNewItem = c.IsNew,
                                                    NewItemId = c.NewItemId,
                                                    NewItemResourceId = c.NewItemResourceId,
                                                    ParentItemO = c.ParentItemO,
                                                    ParentResourceId = c.ParentResourceId,
                                                    IsExcluded = c.IsExcluded
                                                }).ToList();

            foreach (var sup in supListRevision.OrderBy(x => x.SupName))
            {
                foreach (var itm in PackageSupplierPriceRevDetailAlt)
                {
                    GroupingPackageSupplierPriceModel packSupRevDt = new GroupingPackageSupplierPriceModel
                    {
                        RevisionId = itm.RevisionId,
                        SupplierId = sup.SupID,
                        SupplierName = sup.SupName,
                        LastRevisionDate = sup.RevisionDate,
                        AssignedPercentage = (itm.SupplierId == sup.SupID) ? itm.AssignedPercentage : 0,
                        AssignedQty = (itm.SupplierId == sup.SupID) ? itm.AssignedQty : 0,
                        MissedPrice = (itm.SupplierId == sup.SupID) ? itm.MissedPrice : 0,
                        OriginalCurrencyPrice = (itm.SupplierId == sup.SupID) ? itm.OriginalCurrencyPrice : 0,
                        Qty = (itm.SupplierId == sup.SupID) ? itm.Qty : 0,
                        UnitPrice = (itm.SupplierId == sup.SupID) ? itm.UnitPrice : 0,
                        TotalPrice = (itm.SupplierId == sup.SupID) ? itm.TotalPrice : 0,
                        OriginalCurrency = itm.OriginalCurrency,
                        ResourceDescription = itm.ResourceDescription,
                        BoqResourceId = itm.BoqResourceId,
                        ExchRate = itm.ExchRate,
                        ExchRateNow = itm.ExchRateNow,
                        byBoq = itm.byBoq,
                        BoqItemO = itm.BoqItemO,
                        Discount = (itm.SupplierId == sup.SupID) ? itm.Discount : 0,
                        UPriceAfterDiscount = (itm.SupplierId == sup.SupID) ? itm.UPriceAfterDiscount : 0,
                        IsAlternative = itm.IsAlternative,
                        IsNewItem = itm.IsNewItem,
                        NewItemId = itm.NewItemId,
                        NewItemResourceId = itm.NewItemResourceId,
                        ParentItemO = itm.ParentItemO,
                        ParentResourceId = itm.ParentResourceId,
                        isCreatedByThisSupplier = (itm.SupplierId == sup.SupID),
                        IsExcluded = itm.IsExcluded
                    };

                    PackageSupplierPriceRevDetail.Add(packSupRevDt);
                }
            }


            var levels = condQuery.Select(x => new GroupingLevelModel
            {
                LevelName = ""
            }).DistinctBy(x => x.LevelName).OrderBy(x => x.LevelName).ToList();


            if (levels != null)
            {
                foreach (var level in levels)
                {
                    level.GroupingResources = condQuery
                    .GroupBy(x => new {x.ResSeq, x.IsAlternative, x.ResDescription, x.BoqQty, x.BoqUnitMesure, x.IsNewItem, supplier = (x.IsAlternative == true ? x.SupplierId : 0) })
                    .Select(y => new GroupingResourceModel
                    {
                        ResourceSeq = y.First().ResSeq,
                        ResourceDescription = y.First().ResDescription,
                        Unit = y.First().BoqUnitMesure,
                        UnitPrice = y.First().BoqUprice,
                        Qty = y.First().BoqQty,
                        TotalPrice = y.First().BoqQty * y.First().BoqUprice,
                        ValidPerc = true,
                        IsSelected = false,
                        GroupingPackageSuppliersPrices = PackageSupplierPriceRevDetail.Where(x => x.ResourceDescription == y.First().ResDescription && (x.IsAlternative == y.First().IsAlternative)).OrderBy(x => x.SupplierName).ToList(),// PackageSupplierPriceRevDetail.Where(x => x.ResourceDescription == y.First().ResDescription && ((x.IsAlternative == false && x.IsAlternative == y.First().IsAlternative) || (x.IsAlternative == true && x.IsAlternative == y.First().IsAlternative && x.SupplierId == y.First().SupplierId))).OrderBy(x => x.SupplierName).ToList(),
                        QuotationQty = y.First().BoqScopeQty,
                        QuotationAmt = y.First().BoqUprice * y.First().BoqScopeQty,
                        IsNewItem = y.First().IsNewItem,
                        IsAlternative = y.First().IsAlternative,
                        IsExcluded = y.First().IsExcluded,
                        
                    }).ToList();

                    foreach (var res in level.GroupingResources)
                    {
                        ApplyMaximumPriceToMissingSuppliers(res.GroupingPackageSuppliersPrices);

                        if (supId == 0)
                        {
                            byte byBoq;
                            byBoq = PackageSupplierPriceRevDetail.FirstOrDefault().byBoq;

                            if (byBoq == 1)
                            {
                                var minPrice = PackageSupplierPriceRevDetail.Where(p => p.ResourceDescription == res.ResourceDescription && p.UPriceAfterDiscount > 0).Min(p => p.UPriceAfterDiscount);
                                var IdealItem = PackageSupplierPriceRevDetail.Where(p => p.ResourceDescription == res.ResourceDescription && p.UPriceAfterDiscount == minPrice).FirstOrDefault();

                                res.GroupingPackageSuppliersPrices.Add(new GroupingPackageSupplierPriceModel
                                {
                                    SupplierId = 0,
                                    SupplierName = "Ideal",
                                    LastRevisionDate = null,
                                    AssignedPercentage = IdealItem.AssignedPercentage,
                                    AssignedQty = IdealItem.Qty,
                                    MissedPrice = IdealItem.MissedPrice,
                                    OriginalCurrencyPrice = IdealItem.OriginalCurrencyPrice,
                                    Qty = IdealItem.Qty,
                                    UnitPrice = IdealItem.UnitPrice,
                                    TotalPrice = IdealItem.Qty * IdealItem.OriginalCurrencyPrice * IdealItem.ExchRateNow,
                                    BoqItemO = IdealItem.BoqItemO,
                                    OriginalCurrency = IdealItem.OriginalCurrency,
                                    ExchRate = IdealItem.ExchRate,
                                    ExchRateNow = IdealItem.ExchRateNow,
                                    byBoq = byBoq,
                                    Discount = IdealItem.Discount,
                                    UPriceAfterDiscount = (IdealItem.IsExcluded == true) ? 0 : Math.Round((double)(IdealItem.UPriceAfterDiscount), 2),//Math.Round((double)(IdealItem.OriginalCurrencyPrice - (IdealItem.OriginalCurrencyPrice * ((IdealItem.Discount == null) ? 0 : IdealItem.Discount) / 100)), 2)
                                    IsAlternative = IdealItem.IsAlternative,
                                    IsNewItem = IdealItem.IsNewItem,
                                    NewItemId = IdealItem.NewItemId,
                                    NewItemResourceId = IdealItem.NewItemResourceId,
                                    ParentItemO = IdealItem.ParentItemO,
                                    ParentResourceId = IdealItem.ParentResourceId
                                });
                            }
                            else
                            {
                                double minPrice = 0;
                                //if (res.IsAlternative == true)
                                //    minPrice = (double)res.GroupingPackageSuppliersPrices.Where(p => p.BoqResourceId == res.ResourceSeq && p.UPriceAfterDiscount > 0 && p.IsAlternative == res.IsAlternative).Min(p => p.UPriceAfterDiscount);
                                //else
                                if (PackageSupplierPriceRevDetail.Where(p => p.UPriceAfterDiscount > 0).FirstOrDefault() == null)
                                    minPrice = 0;
                                else
                                    minPrice = (double)PackageSupplierPriceRevDetail.Where(p => p.ResourceDescription == res.ResourceDescription && p.UPriceAfterDiscount > 0 && p.IsAlternative == res.IsAlternative && p.IsNewItem == res.IsNewItem).Min(p => p.UPriceAfterDiscount);
                                //AH16062025 minPrice = (double)PackageSupplierPriceRevDetail.Where(p => p.BoqResourceId == res.ResourceSeq && p.UPriceAfterDiscount > 0 && p.IsAlternative == res.IsAlternative).Min(p => p.UPriceAfterDiscount);

                                var IdealItem = PackageSupplierPriceRevDetail.Where(p => p.ResourceDescription == res.ResourceDescription && p.UPriceAfterDiscount == minPrice && p.IsAlternative == res.IsAlternative && p.IsNewItem == res.IsNewItem).FirstOrDefault();
                                //AH16062025 var IdealItem = PackageSupplierPriceRevDetail.Where(p => p.BoqResourceId == res.ResourceSeq && p.UPriceAfterDiscount == minPrice && p.IsAlternative == res.IsAlternative).FirstOrDefault();

                                if (IdealItem != null && minPrice != null)
                                    res.GroupingPackageSuppliersPrices.Add(new GroupingPackageSupplierPriceModel
                                    {
                                        SupplierId = 0,
                                        SupplierName = "Ideal",
                                        LastRevisionDate = null,
                                        AssignedPercentage = IdealItem.AssignedPercentage,
                                        AssignedQty = IdealItem.Qty,
                                        MissedPrice = IdealItem.MissedPrice,
                                        OriginalCurrencyPrice = IdealItem.OriginalCurrencyPrice,
                                        Qty = IdealItem.Qty,
                                        UnitPrice = IdealItem.UnitPrice,
                                        TotalPrice = IdealItem.Qty * IdealItem.UPriceAfterDiscount * IdealItem.ExchRateNow,
                                        BoqItemO = IdealItem.BoqItemO,
                                        OriginalCurrency = IdealItem.OriginalCurrency,
                                        ExchRate = IdealItem.ExchRate,
                                        ExchRateNow = IdealItem.ExchRateNow,
                                        BoqResourceId = IdealItem.BoqResourceId,
                                        byBoq = byBoq,
                                        Discount = IdealItem.Discount,
                                        UPriceAfterDiscount = (IdealItem.IsExcluded == true) ? 0 : Math.Round((double)(IdealItem.UPriceAfterDiscount), 2),//Math.Round((double)(IdealItem.OriginalCurrencyPrice - (IdealItem.OriginalCurrencyPrice * ((IdealItem.Discount == null) ? 0 : IdealItem.Discount) / 100)), 2)
                                        IsAlternative = IdealItem.IsAlternative,
                                        IsNewItem = IdealItem.IsNewItem,
                                        NewItemId = IdealItem.NewItemId,
                                        NewItemResourceId = IdealItem.NewItemResourceId,
                                        ParentItemO = IdealItem.ParentItemO,
                                        ParentResourceId = IdealItem.ParentResourceId
                                    });
                                //}
                            }
                        }

                    }

                }
            }

            List<C> listBudgC = new List<C>();

            listBudgC.Add(new C
            {
                C_Description = "",
                C_TotalBudget = 0,
                GroupingLevels = levels.OrderBy(x => x.GroupingResources.OrderBy(y => y.IsNewItem).ThenBy(z => z.IsAlternative)).ToList(),
            });

            return listBudgC;
        }

        public List<C> GetComparisonSheetByBoq(int packageId, SearchInput input,int supId, string CostConn, string C)
        {
            //C = "1";
            AccDbContext _context = new AccDbContext(CostConn);

            //IEnumerable<BoqRessourcesList> condQuery
            var condQueryItm = (from bb in _context.TblSupplierPackageRevisions
                             join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                             join c in _context.TblRevisionDetails on bb.PrRevId equals c.RdRevisionId
                             join o in _context.TblOriginalBoqVds on c.RdBoqItem equals o.ItemO
                             join b in _context.TblBoqVds on o.ItemO equals b.BoqItem
                             join r in _context.TblResources on b.BoqResSeq equals r.ResSeq
                             where a.SpPackageId == packageId && b.BoqScope == a.SpPackageId && bb.PrRevNo == 0 && (c.IsNew == false || c.IsNew == null)
                             && (c.IsAlternative == false || c.IsAlternative == null) && (supId == 0 || a.SpSupplierId == supId)
                                select new BoqRessourcesList
                             {
                                 RowNumber = o.RowNumber,
                                 SectionO = Convert.ToString(o.SectionO),
                                 ItemO = Convert.ToString(o.ItemO),
                                 DescriptionO = Convert.ToString(o.DescriptionO),
                                 UnitO = Convert.ToString(o.UnitO),
                                 QtyO = o.QtyO,
                                 ScopeQtyO = c.RdQty,
                                 UnitRateO = o.UnitRate,
                                 ScopeO = o.Scope,
                                 BoqSeq = b.BoqSeq,
                                 BoqCtg = Convert.ToString(b.BoqCtg),
                                 BoqUnitMesure = Convert.ToString(b.BoqUnitMesure),
                                 BoqQty = b.BoqQty,
                                 BoqUprice = b.BoqUprice,
                                 BoqDiv = Convert.ToString(b.BoqDiv),
                                 BoqPackage = Convert.ToString(b.BoqPackage),
                                 BoqScope = b.BoqScope,
                                 ResSeq = Convert.ToString(r.ResSeq),
                                 ResDescription = Convert.ToString(r.ResDescription),
                                 IsAlternative = false,
                                 IsNewItem = false,
                                 IsExcluded = c.IsExcluded,
                                 L2 = o.L2,
                                 L3 = o.L3,
                                 L4 = o.L4,
                                 L5 = o.L5,
                                 L6 = o.L6,
                                 C1 = o.C1,
                                 C2 = o.C2,
                                 C3 = o.C3,
                                 C4 = o.C4,
                                 C5 = o.C5,
                                 C6 = o.C6
                             });

            if (input.BOQDiv.Length > 0) condQueryItm = condQueryItm.Where(w => input.BOQDiv.Contains(w.SectionO));
            if (!string.IsNullOrEmpty(input.BOQItem)) condQueryItm = condQueryItm.Where(w => w.ItemO.ToLower().Contains(input.BOQItem.ToLower()));
            if (!string.IsNullOrEmpty(input.BOQDesc)) condQueryItm = condQueryItm.Where(w => w.DescriptionO.ToLower().Contains(input.BOQDesc.ToLower()));
            if (!string.IsNullOrEmpty(input.SheetDesc)) condQueryItm = condQueryItm.Where(w => w.ObSheetDesc == input.SheetDesc);
            if (!string.IsNullOrEmpty(input.FromRow) && !string.IsNullOrEmpty(input.ToRow)) condQueryItm = condQueryItm.Where(w => w.RowNumber >= int.Parse(input.FromRow) && w.RowNumber <= int.Parse(input.ToRow));
            if (input.Package > 0) condQueryItm = condQueryItm.Where(w => w.ScopeO == input.Package);
            if (input.RESDiv.Length > 0) condQueryItm = condQueryItm.Where(w => input.RESDiv.Contains(w.BoqDiv));
            if (input.RESType.Length > 0) condQueryItm = condQueryItm.Where(w => input.RESType.Contains(w.BoqCtg));
            if (!string.IsNullOrEmpty(input.RESDesc)) condQueryItm = condQueryItm.Where(w => w.ResDescription.ToLower().Contains(input.RESDesc.ToLower()));

            var condQueryItm1 = condQueryItm.ToList()
                            .GroupBy(x => new { x.ItemO,x.ResSeq })
                            .Select(p => new BoqRessourcesList
                            {                                                                                                                            
                                RowNumber = p.First().RowNumber,
                                SectionO = p.First().SectionO,
                                ItemO = p.First().ItemO,
                                DescriptionO = p.First().DescriptionO,
                                UnitO = p.First().UnitO,
                                QtyO = p.First().QtyO,
                                ScopeQtyO = p.First().ScopeQtyO,
                                UnitRateO = p.First().UnitRateO,
                                ScopeO = packageId,
                                BoqSeq = p.First().BoqSeq,
                                BoqCtg = p.First().BoqCtg,
                                BoqUnitMesure = p.First().BoqUnitMesure,
                                BoqQty = p.First().BoqQty,
                                BoqUprice = p.First().BoqUprice,
                                BoqDiv ="",
                                BoqPackage ="",
                                BoqScope = packageId,
                                ResSeq = p.First().ResSeq,
                                ResDescription = p.First().ResDescription,
                                IsAlternative = false,
                                IsNewItem = false,
                                IsExcluded = p.First().IsExcluded,                                
                                BoqTotalPrice = p.Sum(c => c.BoqQty * c.BoqUprice),
                                L1 = p.First().L1,
                                L2 = p.First().L2,
                                L3 = p.First().L3,
                                L4 = p.First().L4,
                                L5 = p.First().L5,
                                L6 = p.First().L6,                               
                                C1 = p.First().C1,
                                C2 = p.First().C2,
                                C3 = p.First().C3,
                                C4 = p.First().C4,
                                C5 = p.First().C5,
                                C6 = p.First().C6,                               
                            }).ToList();

            var condQueryItmGrp = condQueryItm1
                            .GroupBy(x => new { x.ItemO })
                            .Select(p => new BoqRessourcesList
                            {
                                RowNumber = p.First().RowNumber,
                                SectionO = p.First().SectionO,
                                ItemO = p.First().ItemO,
                                DescriptionO = p.First().DescriptionO,
                                UnitO = p.First().UnitO,
                                QtyO = p.First().QtyO,
                                ScopeQtyO = p.First().ScopeQtyO,
                                UnitRateO = p.Sum(c => c.BoqQty * c.BoqUprice) / (p.First().QtyO),
                                ScopeO = packageId,
                                BoqSeq = 0,
                                BoqCtg = "",
                                BoqUnitMesure ="",
                                BoqQty = 0,
                                BoqUprice = 0,
                                BoqDiv = "",
                                BoqPackage = "",
                                BoqScope = packageId,
                                ResSeq = "",
                                ResDescription = "",
                                IsAlternative = false,
                                IsNewItem = false,
                                IsExcluded = p.First().IsExcluded,
                                L1 = p.First().L1,
                                L2 = p.First().L2,
                                L3 = p.First().L3,
                                L4 = p.First().L4,
                                L5 = p.First().L5,
                                L6 = p.First().L6,
                                C1 = p.First().C1,
                                C2 = p.First().C2,
                                C3 = p.First().C3,
                                C4 = p.First().C4,
                                C5 = p.First().C5,
                                C6 = p.First().C6,
                            }).ToList();

            //New Items
            var condQueryNew = (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join r in _context.TblRevisionDetails on bb.PrRevId equals r.RdRevisionId
                                join item in _context.NewItems on r.NewItemId equals item.Id
                                where a.SpPackageId == packageId && bb.PrRevNo == 0 && (r.ItemCopiedFromRevision == 0 || r.ItemCopiedFromRevision == null)
                                && (supId == 0 || a.SpSupplierId == supId)
                                select new BoqRessourcesList
                                {
                                    RowNumber = 0,
                                    SectionO = Convert.ToString(""),
                                    ItemO = Convert.ToString(item.Id.ToString()),
                                    DescriptionO = Convert.ToString(r.ItemDescription),
                                    UnitO = Convert.ToString(item.UnitO),
                                    QtyO = (double)r.RdQty,
                                    ScopeQtyO = (double)r.RdQty,
                                    UnitRateO = (double)r.RdPrice,
                                    ScopeO = packageId,
                                    BoqSeq = 0,
                                    BoqCtg = Convert.ToString(""),
                                    BoqUnitMesure = Convert.ToString(item.UnitO),
                                    BoqQty = (double)r.RdQty,
                                    BoqUprice = (double)r.RdPrice,
                                    BoqDiv = Convert.ToString(""),
                                    BoqPackage = Convert.ToString(""),
                                    BoqScope = packageId,
                                    ResSeq = Convert.ToString(""),
                                    ResDescription = Convert.ToString(""),
                                    IsAlternative = false,
                                    IsNewItem = true,
                                    IsExcluded = r.IsExcluded,
                                    L2 = item.L2,
                                    L3 = item.L3,
                                    L4 = item.L4,
                                    L5 = item.L5,
                                    L6 = item.L6,
                                    C1 = item.C1,
                                    C2 = item.C2,
                                    C3 = item.C3,
                                    C4 = item.C4,
                                    C5 = item.C5,
                                    C6 = item.C6
                                }).ToList();

            //Alternative Items
            var condQueryAlt = (from bb in _context.TblSupplierPackageRevisions
                                join a in _context.TblSupplierPackages on bb.PrPackSuppId equals a.SpPackSuppId
                                join r in _context.TblRevisionDetails on bb.PrRevId equals r.RdRevisionId
                                join o in _context.TblOriginalBoqVds on r.ParentItemO equals o.ItemO
                                where (a.SpPackageId == packageId && r.IsAlternative == true && bb.PrRevNo == 0 && (r.ItemCopiedFromRevision == 0 || r.ItemCopiedFromRevision == null))
                                && (supId == 0 || a.SpSupplierId == supId)
                                select new BoqRessourcesList
                                {
                                    RowNumber = o.RowNumber,
                                    SectionO = Convert.ToString(o.SectionO),
                                    ItemO = Convert.ToString(r.RdBoqItem),
                                    DescriptionO = Convert.ToString(r.ItemDescription),
                                    UnitO = Convert.ToString(o.UnitO),
                                    QtyO = r.RdQty,
                                    ScopeQtyO = (double)r.RdQty,
                                    UnitRateO = r.RdPrice,
                                    ScopeO = packageId,
                                    BoqSeq = 0,
                                    BoqCtg = Convert.ToString(""),
                                    BoqUnitMesure = Convert.ToString(o.UnitO),
                                    BoqQty = r.RdQty,
                                    BoqUprice = r.RdPrice,
                                    BoqDiv = Convert.ToString(""),
                                    BoqPackage = Convert.ToString(""),
                                    BoqScope = packageId,
                                    ResSeq = Convert.ToString(""),
                                    ResDescription = Convert.ToString(""),
                                    IsAlternative = true,
                                    IsNewItem = false,
                                    IsExcluded = r.IsExcluded,
                                    L2 = o.L2,
                                    L3 = o.L3,
                                    L4 = o.L4,
                                    L5 = o.L5,
                                    L6 = o.L6,
                                    C1 = o.C1,
                                    C2 = o.C2,
                                    C3 = o.C3,
                                    C4 = o.C4,
                                    C5 = o.C5,
                                    C6 = o.C6
                                }).ToList();

            var condQuery = condQueryItmGrp.ToList();

            foreach (var itm in condQueryNew)
                condQuery.Add(itm);
            foreach (var itm in condQueryAlt)
                condQuery.Add(itm);


            //var items = condQuery
            //.GroupBy(x => new { x.RowNumber, x.SectionO, x.ItemO, x.DescriptionO, x.UnitO, x.QtyO, x.UnitRateO, x.ScopeQtyO, x.IsNewItem, x.IsAlternative, x.IsExcluded })
            //.Select(p => p.FirstOrDefault()).ToList()
            //.Select(p => new GroupingBoqModel
            //{
            //    ItemO = p.ItemO,
            //    DescriptionO = p.DescriptionO,
            //    IsSelected = false,
            //    ValidPerc = true,
            //    RowNumber = p.RowNumber.Value,
            //    Qty = p.QtyO,
            //    UnitPrice = p.UnitRateO,
            //    Unit = p.UnitO,
            //    TotalPrice = (p.QtyO * p.UnitRateO),
            //    QuotationQty = p.ScopeQtyO,
            //    QuotationAmt = (p.ScopeQtyO * p.UnitRateO),
            //    IsNewItem = p.IsNewItem,
            //    IsAlternative = p.IsAlternative,
            //    IsExcluded = p.IsExcluded
            //}).ToList();

            var curList = (from b in _mdbContext.TblCurrencies
                            select b).ToList();

            var usedCur = from cur in curList
                        join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                        join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                        where (a.SpPackageId == packageId && b.PrRevNo == 0)
                        group cur by cur.CurCode into g
                        select new LiveExchange
                        {
                            fromCurrency = g.Key
                        };

            var ExchNowList = (from cur in usedCur                       
                             select new LiveExchange
                             {                              
                                 fromCurrency = cur.fromCurrency,
                                 ExchRateNow = GetExchange(cur.fromCurrency, CostConn)
                             }).ToList();

            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetail;
            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetailAlt;
            List<GroupingPackageSupplierPriceModel> PackageSupplierPriceRevDetailNew;

            var supList = (from b in _mdbContext.TblSuppliers
                           select b).ToList();

                PackageSupplierPriceRevDetail = (from cur in curList
                             join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                             join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                             join sup in supList on a.SpSupplierId equals sup.SupCode
                             where (a.SpPackageId == packageId && b.PrRevNo == 0 && (c.IsNew==false || c.IsNew ==null)
                             && (c.IsAlternative==false || c.IsAlternative ==null) && (supId == 0 || a.SpSupplierId == supId))
                             select new GroupingPackageSupplierPriceModel
                             {
                                 RevisionId=c.RdRevisionId,
                                 SupplierId = sup.SupCode,
                                 SupplierName = sup.SupName,
                                 LastRevisionDate = b.PrRevDate,
                                 AssignedPercentage = c.RdAssignedPerc,
                                 AssignedQty = c.RdAssignedQty,
                                 MissedPrice = c.RdMissedPrice,
                                 OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                 Qty = c.RdQty,
                                 UnitPrice = Math.Round((double)c.RdPrice, 2),
                                 TotalPrice = Math.Round((double)(c.RdQty * c.RdPrice) ,2),
                                 BoqItemO = c.RdBoqItem,// c.ParentItemO != null ? c.ParentItemO : c.RdBoqItem,
                                 OriginalCurrency = cur.CurCode,
                                 ExchRate = b.PrExchRate,
                                 ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                 Discount = c.RdDiscount != null ? c.RdDiscount:0,
                                 UPriceAfterDiscount = c.UnitPriceAfterDiscount!=null ?  Math.Round((double)(c.UnitPriceAfterDiscount), 2) :0,// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                 IsAlternative = c.IsAlternative,
                                 IsNewItem = c.IsNew,
                                 NewItemId = c.NewItemId,
                                 NewItemResourceId = c.NewItemResourceId,
                                 ParentItemO = c.ParentItemO,
                                 ParentResourceId = c.ParentResourceId,
                                 IsExcluded= c.IsExcluded,
                                 //AH21052025
                                 C_Description = (C == "1") ? ((c.C1 != null) ? c.C1 : "") : ((c.C2 != null) ? c.C2 : "")
                                 ///AH21052025
                             }).ToList();

                //Get all Suppliers of this revision
                var supListRevision = PackageSupplierPriceRevDetail
                .GroupBy(x => new { x.SupplierId, x.SupplierName,x.LastRevisionDate,x.RevisionId})
                .Select(p => p.FirstOrDefault()).ToList()
                .Select(p => new Supplier
                {
                    SupID = p.SupplierId,
                    SupName = p.SupplierName,
                    RevisionDate=p.LastRevisionDate,
                    RevisionId=p.RevisionId
                }).ToList();


                //New Items
                PackageSupplierPriceRevDetailNew = (from cur in curList
                                                    join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                                                    join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                                                    join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                                    join sup in supList on a.SpSupplierId equals sup.SupCode
                                                    where (a.SpPackageId == packageId && b.PrRevNo == 0 && c.IsNew == true && (c.ItemCopiedFromRevision == 0 || c.ItemCopiedFromRevision == null) )
                                                    select new GroupingPackageSupplierPriceModel
                                                    {
                                                        RevisionId = c.RdRevisionId,
                                                        SupplierId = sup.SupCode,
                                                        SupplierName = sup.SupName,
                                                        LastRevisionDate = b.PrRevDate,
                                                        AssignedPercentage = c.RdAssignedPerc,
                                                        AssignedQty = c.RdAssignedQty,
                                                        MissedPrice = c.RdMissedPrice,
                                                        OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                                        Qty = c.RdQty,
                                                        UnitPrice = Math.Round((double)c.RdPrice, 2),
                                                        TotalPrice = Math.Round((double)(c.RdQty * c.RdPrice), 2),
                                                        BoqItemO = Convert.ToString(c.NewItemId),// c.ParentItemO != null ? c.ParentItemO : c.NewItemId,
                                                        OriginalCurrency = cur.CurCode,
                                                        ExchRate = b.PrExchRate,
                                                        ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                                        Discount = c.RdDiscount,
                                                        UPriceAfterDiscount = Math.Round((double)(c.UnitPriceAfterDiscount), 2),// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                                        IsAlternative = c.IsAlternative,
                                                        IsNewItem = c.IsNew,
                                                        NewItemId = c.NewItemId,
                                                        NewItemResourceId = c.NewItemResourceId,
                                                        ParentItemO = c.ParentItemO,
                                                        ParentResourceId = c.ParentResourceId,
                                                        IsExcluded = c.IsExcluded,
                                                        ItemDescription = c.ItemDescription,
                                                        //AH21052025
                                                        C_Description = (C == "1") ? ((c.C1 != null) ? c.C1 : "") : ((c.C2 != null) ? c.C2 : "")
                                                        ///AH21052025
                                                    }).ToList();

                foreach (var sup in supListRevision.OrderBy(x => x.SupName))
                {
                    foreach (var itm in PackageSupplierPriceRevDetailNew)
                    {
                        GroupingPackageSupplierPriceModel packSupRevDt = new GroupingPackageSupplierPriceModel
                        {
                            RevisionId = itm.RevisionId,
                            SupplierId = sup.SupID,
                            SupplierName = sup.SupName,
                            LastRevisionDate = sup.RevisionDate,
                            AssignedPercentage = itm.AssignedPercentage,
                            AssignedQty = itm.AssignedQty,//(itm.SupplierId == sup.SupID) ? itm.AssignedQty : 0,
                            MissedPrice = itm.MissedPrice,
                            OriginalCurrencyPrice = itm.OriginalCurrencyPrice,
                            Qty = itm.Qty,
                            UnitPrice = itm.UnitPrice,
                            TotalPrice = itm.TotalPrice,
                            BoqItemO = itm.BoqItemO,
                            OriginalCurrency = itm.OriginalCurrency,
                            ExchRate = itm.ExchRate,
                            ExchRateNow = itm.ExchRateNow,
                            Discount = itm.Discount,
                            UPriceAfterDiscount = itm.UPriceAfterDiscount,
                            IsAlternative = itm.IsAlternative,
                            IsNewItem = itm.IsNewItem,
                            NewItemId = itm.NewItemId,
                            NewItemResourceId = itm.NewItemResourceId,
                            ParentItemO = itm.ParentItemO,
                            ParentResourceId = itm.ParentResourceId,
                            isCreatedByThisSupplier = (itm.SupplierId == sup.SupID),
                            IsExcluded = itm.IsExcluded,
                            //AH21052025
                            C_Description = itm.C_Description
                            ///AH21052025
                        };

                        PackageSupplierPriceRevDetail.Add(packSupRevDt);

                    /*Add Items those added by another Supplier */
                    var ItemRevDtl = _context.TblRevisionDetails.Where(x => x.RdRevisionId == sup.RevisionId && x.RdBoqItem == itm.BoqItemO && x.IsNew==true).FirstOrDefault();
                    if (ItemRevDtl == null)
                    {
                        var revdtl = new TblRevisionDetail()
                        {
                            RdRevisionId = (int)sup.RevisionId,
                            RdResourceSeq = "0",
                            RdBoqItem = itm.BoqItemO,
                            RdPrice = itm.UnitPrice,
                            RdPriceOrigCurrency = itm.OriginalCurrencyPrice,
                            RdQty = itm.Qty,
                            RdQuotationQty = itm.Qty,
                            RdAssignedPerc = 0,
                            RdAssignedQty = 0,
                            RdMissedPrice = itm.MissedPrice,
                            RdDiscount = itm.Discount,
                            IsAlternative = itm.IsAlternative,
                            IsNew = itm.IsNewItem,
                            NewItemId = itm.NewItemId,
                            NewItemResourceId = itm.NewItemResourceId,
                            ParentItemO = itm.ParentItemO,
                            ParentResourceId = itm.ParentResourceId,
                            ResourceDescription = "",
                            ItemDescription = itm.ItemDescription,
                            UnitPriceAfterDiscount = itm.UPriceAfterDiscount,
                            TotalPrice = itm.TotalPrice,
                            ItemCopiedFromRevision = itm.RevisionId
                        };

                        _context.Add<TblRevisionDetail>(revdtl);
                        _context.SaveChanges();
                    }
                }
                }

                //Alternative Items
                PackageSupplierPriceRevDetailAlt = (from cur in curList
                                             join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                                             join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                             join sup in supList on a.SpSupplierId equals sup.SupCode
                                             where (a.SpPackageId == packageId && b.PrRevNo == 0 && c.IsAlternative == true && (c.ItemCopiedFromRevision == 0 || c.ItemCopiedFromRevision == null))
                                             select new GroupingPackageSupplierPriceModel
                                             {
                                                 RevisionId = c.RdRevisionId,
                                                 SupplierId = sup.SupCode,
                                                 SupplierName = sup.SupName,
                                                 LastRevisionDate = b.PrRevDate,
                                                 AssignedPercentage = c.RdAssignedPerc,
                                                 AssignedQty = c.RdAssignedQty,
                                                 MissedPrice = c.RdMissedPrice,
                                                 OriginalCurrencyPrice = c.RdPriceOrigCurrency,
                                                 Qty = c.RdQty,
                                                 UnitPrice = Math.Round((double)c.RdPrice, 2),
                                                 TotalPrice = Math.Round((double)(c.RdQty * c.RdPrice), 2),
                                                 BoqItemO = c.RdBoqItem , // c.ParentItemO != null ? c.ParentItemO : c.RdBoqItem,
                                                 OriginalCurrency = cur.CurCode,
                                                 ExchRate = b.PrExchRate,
                                                 ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow,
                                                 Discount = c.RdDiscount,
                                                 UPriceAfterDiscount = Math.Round((double)(c.UnitPriceAfterDiscount), 2),// Math.Round((double)(c.RdPriceOrigCurrency - (c.RdPriceOrigCurrency * ((c.RdDiscount == null) ? 0 : c.RdDiscount) / 100)),2)
                                                 IsAlternative = c.IsAlternative,
                                                 IsNewItem = c.IsNew,
                                                 NewItemId = c.NewItemId,
                                                 NewItemResourceId = c.NewItemResourceId,
                                                 ParentItemO = c.ParentItemO,
                                                 ParentResourceId = c.ParentResourceId,
                                                 IsExcluded = c.IsExcluded,
                                                 ItemDescription=c.ItemDescription,
                                                 //AH21052025
                                                 C_Description = (C == "1") ? ((c.C1 != null) ? c.C1 :"") : ((c.C2 != null) ? c.C2 : "") 
                                                 ///AH21052025
                                             }).ToList();

                foreach (var sup in supListRevision.OrderBy(x => x.SupName))
                {
                    foreach (var itm in PackageSupplierPriceRevDetailAlt)
                    {
                        GroupingPackageSupplierPriceModel packSupRevDt = new GroupingPackageSupplierPriceModel
                        {
                            RevisionId = itm.RevisionId,
                            SupplierId = sup.SupID,
                            SupplierName = sup.SupName,
                            LastRevisionDate = sup.RevisionDate,
                            AssignedPercentage = itm.AssignedPercentage,//(itm.SupplierId == sup.SupID) ? itm.AssignedPercentage : 0,
                            AssignedQty = itm.AssignedQty,//(itm.SupplierId == sup.SupID) ? itm.AssignedQty : 0,
                            MissedPrice = itm.MissedPrice,//(itm.SupplierId == sup.SupID) ? itm.MissedPrice : 0,
                            OriginalCurrencyPrice = itm.OriginalCurrencyPrice,//(itm.SupplierId == sup.SupID) ? itm.OriginalCurrencyPrice : 0,
                            Qty = itm.Qty,//(itm.SupplierId == sup.SupID) ? itm.Qty : 0,
                            UnitPrice = itm.UnitPrice,//(itm.SupplierId == sup.SupID) ? itm.UnitPrice : 0,
                            TotalPrice = itm.TotalPrice,//(itm.SupplierId == sup.SupID) ? itm.TotalPrice : 0,
                            BoqItemO = itm.BoqItemO,
                            OriginalCurrency = itm.OriginalCurrency,
                            ExchRate = itm.ExchRate,
                            ExchRateNow = itm.ExchRateNow,
                            Discount = itm.Discount, //(itm.SupplierId == sup.SupID) ? itm.Discount : 0,
                            UPriceAfterDiscount = itm.UPriceAfterDiscount,// (itm.SupplierId == sup.SupID) ? itm.UPriceAfterDiscount : 0,
                            IsAlternative = itm.IsAlternative,
                            IsNewItem = itm.IsNewItem,
                            NewItemId = itm.NewItemId,
                            NewItemResourceId = itm.NewItemResourceId,
                            ParentItemO = itm.ParentItemO,
                            ParentResourceId = itm.ParentResourceId,
                            isCreatedByThisSupplier = (itm.SupplierId == sup.SupID),
                            IsExcluded = itm.IsExcluded,
                            //AH21052025
                            C_Description = itm.C_Description
                            ///AH21052025
                        };

                        PackageSupplierPriceRevDetail.Add(packSupRevDt);

                    /*Add Items those added from another Supplier */
                    var ItemRevDtl = _context.TblRevisionDetails.Where(x => x.RdRevisionId == sup.RevisionId && x.RdBoqItem == itm.BoqItemO && x.IsAlternative == true).FirstOrDefault();
                        if (ItemRevDtl==null)
                        {
                            var revdtl = new TblRevisionDetail()
                            {
                                RdRevisionId =(int) sup.RevisionId,
                                RdResourceSeq = "0",
                                RdBoqItem = itm.BoqItemO,
                                RdPrice = itm.UnitPrice,
                                RdPriceOrigCurrency = itm.OriginalCurrencyPrice,
                                RdQty = itm.Qty,
                                RdQuotationQty = itm.Qty,
                                RdAssignedPerc=0,
                                RdAssignedQty=0,
                                RdMissedPrice = itm.MissedPrice,
                                RdDiscount = itm.Discount,
                                IsAlternative = itm.IsAlternative,
                                IsNew = itm.IsNewItem,
                                NewItemId = itm.NewItemId,
                                NewItemResourceId = itm.NewItemResourceId,
                                ParentItemO = itm.ParentItemO,
                                ParentResourceId = itm.ParentResourceId,
                                ResourceDescription = "",
                                ItemDescription = itm.ItemDescription,
                                UnitPriceAfterDiscount = itm.UPriceAfterDiscount,
                                TotalPrice = itm.TotalPrice,
                                ItemCopiedFromRevision= itm.RevisionId
                            };

                        _context.Add<TblRevisionDetail>(revdtl);
                        _context.SaveChanges();
                        }
                    }
                }


            var levels = condQuery.Select(x => new GroupingLevelModel
            {
                LevelName = (x.L2 != null ? "L2~" + x.L2 : "") +
                                      (x.L3 != null ? "|L3~" + x.L3 : "") +
                                      (x.L4 != null ? "|L4~" + x.L4 : "") +
                                      (x.L5 != null ? "|L5~" + x.L5 : "") +
                                      (x.L6 != null ? "|L6~" + x.L6 : "") +
                                      (x.C1 != null ? "|C1~" + x.C1 : "") +
                                      (x.C2 != null ? "|C2~" + x.C2 : "") +
                                      (x.C3 != null ? "|C3~" + x.C3 : "") +
                                      (x.C4 != null ? "|C4~" + x.C4 : "") +
                                      (x.C5 != null ? "|C5~" + x.C5 : "") +
                                      (x.C6 != null ? "|C6~" + x.C6 : "")  ,
                C_Description = (C == "1") ? ((x.C1 != null) ? x.C1 : "") : ((x.C2 != null) ? x.C2 : "")
            }).DistinctBy(x => x.LevelName).OrderBy(x => x.LevelName).ToList();


//AH21052025
            var listC1 = new List<C>();
            List<C> listBudgC = new List<C>();
            List<GroupingPackageSupplierPriceModel> listSuppPriceC=new List<GroupingPackageSupplierPriceModel>(); ;
            
            if (C == "1")
            {
                //Get Total Budget for C
                listC1 = condQuery
                    .GroupBy(x => new { x.C1, x.ItemO, x.QtyO, x.UnitRateO })
                    .Select(p => p.FirstOrDefault()).ToList()
                    .Select(p => new C
                    {
                        C_Description = p.C1,
                        C_TotalBudget = p.QtyO * p.UnitRateO
                    }).ToList();
            }
            else
            {
                listC1 = condQuery
                    .GroupBy(x => new { x.C2, x.ItemO, x.QtyO, x.UnitRateO })
                    .Select(p => p.FirstOrDefault()).ToList()
                    .Select(p => new C
                    {
                        C_Description = p.C2,
                        C_TotalBudget = p.QtyO * p.UnitRateO
                    }).ToList();
            }

            listBudgC = listC1
               .GroupBy(x => new { x.C_Description })
               //.Select(p => p.FirstOrDefault()).ToList()
               .Select(p => new C
               {
                   C_Description = p.First().C_Description,
                   C_TotalBudget = p.Sum(x => x.C_TotalBudget)
               }).ToList();

            //Get Supplier Price for C
            listSuppPriceC = PackageSupplierPriceRevDetail
               .GroupBy(x => new { x.C_Description, x.SupplierName })
               //.Select(p => p.FirstOrDefault()).ToList()
               .Select(p => new GroupingPackageSupplierPriceModel
               {
                   C_Description = p.First().C_Description,
                   SupplierName = p.First().SupplierName,
                   TotalPrice = p.Sum(x => (x.UPriceAfterDiscount * x.Qty * x.ExchRateNow))
               }).ToList();
            ///AH21052025

            if (levels != null)
            {
                foreach (var c in listBudgC)
                {
                    c.C_TotalBudget = listBudgC.Where(x => x.C_Description == c.C_Description).Select(l => l.C_TotalBudget).FirstOrDefault();
                    c.GroupingSupplierC_Prices = listSuppPriceC.Where(x => x.C_Description == c.C_Description).OrderBy(x => x.SupplierName).ToList();
                    c.GroupingLevels = levels.Where(x => x.C_Description == c.C_Description).ToList();
                    c.GroupingSupplierC_Prices.Add(new GroupingPackageSupplierPriceModel { SupplierName="Ideal" ,C_Description= c.C_Description, TotalPrice=0 });

                    double totPrice = 0;   // Ideal total of this C (all its levels)

                    foreach (var groupingLevel in c.GroupingLevels)
                    {
                        groupingLevel.Items = condQuery
                        .GroupBy(x => new { x.RowNumber, x.SectionO, x.ItemO, x.DescriptionO, x.UnitO, x.QtyO, x.UnitRateO, x.ScopeQtyO, x.IsNewItem, x.IsAlternative, x.IsExcluded })
                        .Select(p => p.FirstOrDefault()).ToList()
                        .Select(p => new GroupingBoqModel
                        {
                            ItemO = p.ItemO,
                            DescriptionO = p.DescriptionO,
                            IsSelected = false,
                            ValidPerc = true,
                            RowNumber = p.RowNumber.Value,
                            Qty = p.QtyO,
                            UnitPrice = p.UnitRateO,
                            Unit = p.UnitO,
                            TotalPrice = (p.QtyO * p.UnitRateO),
                            QuotationQty = p.ScopeQtyO,
                            QuotationAmt = (p.ScopeQtyO * p.UnitRateO),
                            IsNewItem = p.IsNewItem,
                            IsAlternative = p.IsAlternative,
                            IsExcluded = p.IsExcluded,
                            LevelName = (p.L2 != null ? "L2~" + p.L2 : "") +
                                 (p.L3 != null ? "|L3~" + p.L3 : "") +
                                 (p.L4 != null ? "|L4~" + p.L4 : "") +
                                 (p.L5 != null ? "|L5~" + p.L5 : "") +
                                 (p.L6 != null ? "|L6~" + p.L6 : "") +
                                 (p.C1 != null ? "|C1~" + p.C1 : "") +
                                 (p.C2 != null ? "|C2~" + p.C2 : "") +
                                 (p.C3 != null ? "|C3~" + p.C3 : "") +
                                 (p.C4 != null ? "|C4~" + p.C4 : "") +
                                 (p.C5 != null ? "|C5~" + p.C5 : "") +
                                 (p.C6 != null ? "|C6~" + p.C6 : ""),
                            C = (C == "1") ? p.C1 : p.C2
                        }).Where(x => x.LevelName == groupingLevel.LevelName).OrderBy(a => a.ItemO).ToList();

                        foreach (var item in groupingLevel.Items)
                        {
                            item.GroupingPackageSuppliersPrices = PackageSupplierPriceRevDetail.Where(x => x.BoqItemO == item.ItemO).OrderBy(x => x.SupplierName).ToList();

                            ApplyMaximumPriceToMissingSuppliers(item.GroupingPackageSuppliersPrices);

                            if (supId == 0)
                            {
                                var minPrice = PackageSupplierPriceRevDetail.Where(p => p.BoqItemO == item.ItemO && p.UPriceAfterDiscount > 0).Min(p => p.UPriceAfterDiscount);
                                var IdealItem = PackageSupplierPriceRevDetail.Where(p => p.BoqItemO == item.ItemO && p.UPriceAfterDiscount == minPrice).FirstOrDefault();
                                var minQty = PackageSupplierPriceRevDetail.Where(p => p.BoqItemO == item.ItemO && p.UPriceAfterDiscount > 0).Min(p => p.Qty);
                                var IdealItemQty = PackageSupplierPriceRevDetail.Where(p => p.BoqItemO == item.ItemO && p.Qty == minQty).FirstOrDefault();

                                if (IdealItem != null)
                                {
                                    // Excluded item (Excl. ticked) => no amount for the Ideal supplier
                                    bool idealExcluded = item.IsExcluded == true || IdealItem.IsExcluded == true;
                                    double idealTotal = idealExcluded ? 0 :
                                        ((IdealItemQty?.Qty ?? IdealItem.Qty) * IdealItem.UPriceAfterDiscount * IdealItem.ExchRateNow) ?? 0;

                                    item.GroupingPackageSuppliersPrices.Add(new GroupingPackageSupplierPriceModel
                                    {
                                        SupplierId = 0,
                                        SupplierName = "Ideal",
                                        LastRevisionDate = null,
                                        AssignedPercentage = IdealItem.AssignedPercentage,
                                        AssignedQty = idealExcluded ? 0 : IdealItem.Qty,
                                        MissedPrice = IdealItem.MissedPrice,
                                        OriginalCurrencyPrice = IdealItem.OriginalCurrencyPrice,
                                        Qty = idealExcluded ? 0 : (IdealItemQty?.Qty ?? IdealItem.Qty),
                                        UnitPrice = IdealItem.UnitPrice,
                                        TotalPrice = idealTotal,
                                        BoqItemO = IdealItem.BoqItemO,
                                        OriginalCurrency = IdealItem.OriginalCurrency,
                                        ExchRate = IdealItem.ExchRate,
                                        ExchRateNow = IdealItem.ExchRateNow,
                                        Discount = IdealItem.Discount,
                                        UPriceAfterDiscount = idealExcluded ? 0 : Math.Round((double)(IdealItem.UPriceAfterDiscount), 2),//Math.Round((double)(IdealItem.OriginalCurrencyPrice - (IdealItem.OriginalCurrencyPrice * ((IdealItem.Discount == null) ? 0 : IdealItem.Discount) / 100)), 2)
                                        IsAlternative = IdealItem.IsAlternative,
                                        IsNewItem = IdealItem.IsNewItem,
                                        NewItemId = IdealItem.NewItemId,
                                        NewItemResourceId = IdealItem.NewItemResourceId,
                                        ParentItemO = IdealItem.ParentItemO,
                                        ParentResourceId = IdealItem.ParentResourceId,
                                        C_Description= IdealItem.C_Description
                                    });

                                     totPrice += idealTotal;
                                }
                            }
                        }

                    }

                    c.GroupingSupplierC_Prices.Where(x => x.C_Description == c.C_Description && x.SupplierName == "Ideal").FirstOrDefault().TotalPrice = totPrice;                                
                }
            }

            RefreshSupplierCTotals(listBudgC);

            return listBudgC;
        }

        public List<GroupingBoqGroupModel> GetComparisonSheetBoqByGroup(int packageId, SearchInput input, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            IEnumerable<BoqRessourcesList> condQuery = (from o in _context.TblOriginalBoqVds
                                                        join b in _context.TblBoqVds on o.ItemO equals b.BoqItem
                                                        join r in _context.TblResources on b.BoqResSeq equals r.ResSeq
                                                        join g in _context.ComparisonPackageGroups on o.GroupId equals g.Id
                                                        where o.Scope == packageId
                                                        select new BoqRessourcesList
                                                        {
                                                            RowNumber = o.RowNumber,
                                                            SectionO = o.SectionO,
                                                            ItemO = o.ItemO,
                                                            DescriptionO = o.DescriptionO,
                                                            UnitO = o.UnitO,
                                                            QtyO = o.QtyO,
                                                            UnitRateO = o.UnitRate,
                                                            ScopeO = o.Scope,
                                                            BoqSeq = b.BoqSeq,
                                                            BoqCtg = b.BoqCtg,
                                                            BoqUnitMesure = b.BoqUnitMesure,
                                                            BoqQty = b.BoqQty,
                                                            BoqUprice = o.UnitRate,
                                                            BoqDiv = b.BoqDiv,
                                                            BoqPackage = b.BoqPackage,
                                                            BoqScope = b.BoqScope,
                                                            ResSeq = r.ResSeq,
                                                            ResDescription = r.ResDescription,
                                                            GroupName = g.Name,
                                                            GroupId = g.Id
                                                        });

            if (input.BOQDiv.Length > 0) condQuery = condQuery.Where(w => input.BOQDiv.Contains(w.SectionO));
            if (!string.IsNullOrEmpty(input.BOQItem)) condQuery = condQuery.Where(w => w.ItemO.ToLower().Contains(input.BOQItem.ToLower()));
            if (!string.IsNullOrEmpty(input.BOQDesc)) condQuery = condQuery.Where(w => w.DescriptionO.ToLower().Contains(input.BOQDesc.ToLower()));
            if (!string.IsNullOrEmpty(input.SheetDesc)) condQuery = condQuery.Where(w => w.ObSheetDesc == input.SheetDesc);
            if (!string.IsNullOrEmpty(input.FromRow) && !string.IsNullOrEmpty(input.ToRow)) condQuery = condQuery.Where(w => w.RowNumber >= int.Parse(input.FromRow) && w.RowNumber <= int.Parse(input.ToRow));
            if (input.Package > 0) condQuery = condQuery.Where(w => w.ScopeO == input.Package);
            if (input.RESDiv.Length > 0) condQuery = condQuery.Where(w => input.RESDiv.Contains(w.BoqDiv));
            if (input.RESType.Length > 0) condQuery = condQuery.Where(w => input.RESType.Contains(w.BoqCtg));
            if (!string.IsNullOrEmpty(input.RESDesc)) condQuery = condQuery.Where(w => w.ResDescription.ToLower().Contains(input.RESDesc.ToLower()));


            var groups = condQuery
                .GroupBy(x => new { x.GroupId, x.GroupName })
                //.Select(p => p.Gr)
                .Select(p => new GroupingBoqGroupModel
                {
                    Id = p.First().GroupId.HasValue ? p.First().GroupId.Value : 0,
                    Name = p.First().GroupName,
                    ValidPerc = true,
                    TotalQty = p.Sum(c => c.QtyO),
                    TotalPrice = p.Sum(c => c.QtyO * c.UnitRateO)
                }).ToList();

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var usedCur = from cur in curList
                          join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                          join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                          where (a.SpPackageId == packageId && b.PrRevNo == 0)
                          group cur by cur.CurCode into g
                          select new LiveExchange
                          {
                              fromCurrency = g.Key
                          };

            var ExchNowList = (from cur in usedCur
                               select new LiveExchange
                               {
                                   fromCurrency = cur.fromCurrency,
                                   ExchRateNow = GetExchange(cur.fromCurrency, CostConn)
                               }).ToList();
            var supList = (from b in _mdbContext.TblSuppliers
                           select b).ToList();

            var querySupp = (from cur in curList
                             join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                             join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                             join sup in supList on a.SpSupplierId equals sup.SupCode
                             join boq in _context.TblOriginalBoqVds on c.RdBoqItem equals boq.ItemO
                             join g in _context.ComparisonPackageGroups on boq.GroupId equals g.Id
                             where (a.SpPackageId == packageId && boq.Scope == packageId && b.PrRevNo == 0)
                             select new GroupingPackageSupplierPriceModel
                             {
                                 SupplierId = sup.SupCode,
                                 SupplierName = sup.SupName,
                                 LastRevisionDate = b.PrRevDate,
                                 AssignedPercentage = c.RdAssignedPerc,
                                 AssignedQty = c.RdAssignedQty,
                                 MissedPrice = c.RdMissedPrice,
                                 TotalPrice = (c.RdAssignedQty * c.RdPriceOrigCurrency),
                                 GroupId = g.Id,
                                 OriginalCurrency = cur.CurCode,
                                 ExchRate = b.PrExchRate,
                                 ExchRateNow = ExchNowList.Find(x => x.fromCurrency == cur.CurCode).ExchRateNow
                             }).ToList();

            foreach (var group in groups)
            {
                var lsst = querySupp.Where(x => x.GroupId == group.Id).ToList();
                group.GroupingPackageSuppliersPrices = lsst
                    .GroupBy(x => new {
                        x.SupplierId,
                        x.SupplierName
                    })
                    .Select(p => new GroupingPackageSupplierPriceModel
                    {
                        SupplierId = p.First().SupplierId,
                        SupplierName = p.First().SupplierName,
                        LastRevisionDate = p.First().LastRevisionDate,
                        AssignedPercentage = p.First().AssignedPercentage,
                        MissedPrice = p.First().MissedPrice,
                        TotalPrice = p.Sum(c => c.TotalPrice) * p.First().ExchRateNow,
                        OriginalCurrency = p.First().OriginalCurrency,
                        ExchRate = p.First().ExchRate,
                        ExchRateNow = p.First().ExchRateNow
                    }).OrderBy(x => x.SupplierName).ToList();
            }
            return groups;
        }

        public List<GroupingBoqGroupModel> GetComparisonSheetResourcesByGroup(int packageId, SearchInput input, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            IEnumerable<BoqRessourcesList> condQuery = (from o in _context.TblOriginalBoqVds
                                                        join b in _context.TblBoqVds on o.ItemO equals b.BoqItem
                                                        join r in _context.TblResources on b.BoqResSeq equals r.ResSeq
                                                        join g in _context.ComparisonPackageGroups on b.GroupId equals g.Id
                                                        where o.Scope == packageId
                                                        select new BoqRessourcesList
                                                        {
                                                            RowNumber = o.RowNumber,
                                                            SectionO = o.SectionO,
                                                            ItemO = o.ItemO,
                                                            DescriptionO = o.DescriptionO,
                                                            UnitO = o.UnitO,
                                                            QtyO = o.QtyO,
                                                            UnitRateO = o.UnitRate,
                                                            ScopeO = o.Scope,
                                                            BoqSeq = b.BoqSeq,
                                                            BoqCtg = b.BoqCtg,
                                                            BoqUnitMesure = b.BoqUnitMesure,
                                                            BoqQty = b.BoqQty,
                                                            BoqUprice = b.BoqUprice,
                                                            BoqDiv = b.BoqDiv,
                                                            BoqPackage = b.BoqPackage,
                                                            BoqScope = b.BoqScope,
                                                            ResSeq = r.ResSeq,
                                                            ResDescription = r.ResDescription,
                                                            GroupName = g.Name,
                                                            GroupId = g.Id
                                                        });

            if (input.BOQDiv.Length > 0) condQuery = condQuery.Where(w => input.BOQDiv.Contains(w.SectionO));
            if (!string.IsNullOrEmpty(input.BOQItem)) condQuery = condQuery.Where(w => w.ItemO.ToLower().Contains(input.BOQItem.ToLower()));
            if (!string.IsNullOrEmpty(input.BOQDesc)) condQuery = condQuery.Where(w => w.DescriptionO.ToLower().Contains(input.BOQDesc.ToLower()));
            if (!string.IsNullOrEmpty(input.SheetDesc)) condQuery = condQuery.Where(w => w.ObSheetDesc == input.SheetDesc);
            if (!string.IsNullOrEmpty(input.FromRow) && !string.IsNullOrEmpty(input.ToRow)) condQuery = condQuery.Where(w => w.RowNumber >= int.Parse(input.FromRow) && w.RowNumber <= int.Parse(input.ToRow));
            if (input.Package > 0) condQuery = condQuery.Where(w => w.ScopeO == input.Package);
            if (input.RESDiv.Length > 0) condQuery = condQuery.Where(w => input.RESDiv.Contains(w.BoqDiv));
            if (input.RESType.Length > 0) condQuery = condQuery.Where(w => input.RESType.Contains(w.BoqCtg));
            if (!string.IsNullOrEmpty(input.RESDesc)) condQuery = condQuery.Where(w => w.ResDescription.ToLower().Contains(input.RESDesc.ToLower()));


            var groups = condQuery
                .GroupBy(x => new { x.GroupId, x.GroupName })
                //.Select(p => p.Gr)
                .Select(p => new GroupingBoqGroupModel
                {
                    Id = p.First().GroupId.HasValue ? p.First().GroupId.Value : 0,
                    Name = p.First().GroupName,
                    ValidPerc = true,
                    TotalPrice = p.Sum(c => c.BoqQty * c.BoqUprice)
                }).ToList();

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var usedCur = from cur in curList
                          join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                          join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                          where (a.SpPackageId == packageId && b.PrRevNo == 0)
                          group cur by cur.CurCode into g
                          select new LiveExchange
                          {
                              fromCurrency = g.Key
                          };

            var ExchNowList = (from cur in usedCur
                               select new LiveExchange
                               {
                                   fromCurrency = cur.fromCurrency,
                                   ExchRateNow = GetExchange(cur.fromCurrency, CostConn)
                               }).ToList();
            var supList = (from b in _mdbContext.TblSuppliers
                           select b).ToList();


            var querySupp = (from cur in curList
                             join b in _context.TblSupplierPackageRevisions on cur.CurId equals b.PrCurrency
                             join a in _context.TblSupplierPackages on b.PrPackSuppId equals a.SpPackSuppId
                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                             join sup in supList on a.SpSupplierId equals sup.SupCode
                             join boq in _context.TblBoqVds on c.RdResourceSeq equals boq.BoqResSeq
                             join o in _context.TblOriginalBoqVds on boq.BoqItem equals o.ItemO
                             join g in _context.ComparisonPackageGroups on boq.GroupId equals g.Id
                             where (a.SpPackageId == packageId && boq.BoqScope == packageId && b.PrRevNo == 0)
                             select new GroupingPackageSupplierPriceModel
                             {
                                 SupplierId = sup.SupCode,
                                 SupplierName = sup.SupName,
                                 LastRevisionDate = b.PrRevDate,
                                 AssignedPercentage = c.RdAssignedPerc,
                                 AssignedQty = c.RdAssignedQty,
                                 MissedPrice = c.RdMissedPrice,
                                 TotalPrice = (c.RdAssignedQty * c.RdPriceOrigCurrency),
                                 GroupId = g.Id,
                                 OriginalCurrency = cur.CurCode,
                                 ExchRate = b.PrExchRate,
                                 ExchRateNow = ExchNowList.Find(x=> x.fromCurrency ==cur.CurCode).ExchRateNow
                             }).ToList();

            foreach (var group in groups)
            {
                var lsst = querySupp.Where(x => x.GroupId == group.Id).ToList();
                group.GroupingPackageSuppliersPrices = lsst
                    .GroupBy(x => new { x.SupplierId, 
                        x.SupplierName
                        })
                    .Select(p => new GroupingPackageSupplierPriceModel
                    {
                        SupplierId = p.First().SupplierId,
                        SupplierName = p.First().SupplierName,
                        LastRevisionDate = p.First().LastRevisionDate,
                        AssignedPercentage = p.First().AssignedPercentage,
                        MissedPrice = p.First().MissedPrice,
                        TotalPrice = p.Sum(c => c.TotalPrice) * p.First().ExchRateNow,
                        OriginalCurrency = p.First().OriginalCurrency,
                        ExchRate = p.First().ExchRate,
                        ExchRateNow =p.First().ExchRateNow
                    }).OrderBy(x => x.SupplierName).ToList();
            }
            return groups;
        }

        public string GetComparisonSheet_Excel(int packageId, SearchInput input, List<boqPackageList> boqPackageList, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn, bool Pdf)
        {
            
            AccDbContext _context = new AccDbContext(CostConn);

            //AH16062025
            //List<GroupingLevelModel> levels = GetComparisonSheet(packageId, input, 0, CostConn, "1");
            List<C> levels = GetComparisonSheet(packageId, input,0, CostConn,"1");
            ///AH16062025

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>();

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("BOQ Comparison");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = false; // allow resize / filter / freeze / copy

                int row=0, j, c;

                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Comparison Sheet ";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[5, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[5, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["E6:F6"].Merge = true;
                worksheet.Cells[6, 5].Value = "ACC budget";
                worksheet.Cells[6, 5].Style.Font.Bold = true;
                worksheet.Cells[6, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Column(5).Width = 20;

                row = 9;
                foreach (var levelC in levels)
                {
                    int cStartRow = row;
                    foreach (var g in levelC.GroupingLevels)
                    {
                        if (g.GroupingResources.Count > 0)
                        {
                            GroupingResourceModel item1 = g.GroupingResources.First();
                            //GroupingResourceModel sup = item1.GroupingPackageSuppliersPrices.First();
                            string boq = item1.ResourceSeq;

                            var SupList = item1.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();

                            int col = 7;
                            int m = 7;
                            foreach (var l in SupList)
                            {
                                worksheet.Cells[6, m].Value = l.SupplierName == "Ideal" ? l.SupplierName : l.SupplierName + " " + DateTime.Parse(l.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                                worksheet.Cells[6, m].Style.Font.Bold = true;
                                worksheet.Columns[m].Style.WrapText = true;
                                worksheet.Column(m).AutoFit();
                                worksheet.Cells[6, m].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                                worksheet.Cells[6, m, 6, m + 5].Merge = true;
                                m = m + 6;
                                if (!suppliers.Contains(l.SupplierName))
                                    suppliers.Add(l.SupplierName.ToString());

                                col++;
                            }
                        }

                        int dataRow = row;
                        row = 7;
                        worksheet.Cells[row, 1].Value = "No";
                        worksheet.Cells[row, 2].Value = "Description";
                        worksheet.Column(2).Width = 70;
                        worksheet.Columns[2].Style.WrapText = true;
                        //worksheet.Column(2).AutoFit();
                        worksheet.Cells[row, 3].Value = "Unit";
                        worksheet.Cells[row, 4].Value = "Qty Total";
                        worksheet.Cells[row, 5].Value = "Unit Price";
                        worksheet.Cells[row, 6].Value = "Total Price";
                        worksheet.Column(6).Width = 20;
                        worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                        worksheet.Cells[row, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                        row = dataRow;
                        j = 0;
                        //foreach (var item in level.Items)
                        //{
                        //    worksheet.Cells[row, 1].Value = j++;
                        //    worksheet.Column(2).Width = 70;
                        //    worksheet.Cells[row, 1].Value = (item.ItemO) == null ? "" : item.ItemO;
                        //    worksheet.Cells[row, 2].Value = (item.DescriptionO) == null ? "" : item.DescriptionO;
                        //    worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        //    worksheet.Columns[2].Style.WrapText = true;

                        //    row++;

                        foreach (var res in g.GroupingResources)
                        {
                            worksheet.Cells[row, 2].Value = (res.ResourceDescription) == null ? "" : res.ResourceDescription;
                            worksheet.Cells[row, 3].Value = (res.Unit) == null ? "" : res.Unit;
                            worksheet.Cells[row, 4].Value = (res.Qty) == null ? "" : res.Qty;
                            worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.0";
                            worksheet.Cells[row, 5].Value = (res.UnitPrice) == null ? "" : res.UnitPrice;
                            worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.0";
                            worksheet.Cells[row, 6].Value = (res.TotalPrice) == null ? "" : res.TotalPrice;
                            worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.0";

                            int col = 0;
                            foreach (var suplier in suppliers)
                            {
                                var v = worksheet.Cells[7, 7 + col].Value;
                                if (v == null)
                                {
                                    worksheet.Cells[7, 7 + col].Value = "Assigned Qty";
                                    worksheet.Cells[7, 8 + col].Value = "Supp. Qty";
                                    worksheet.Cells[7, 9 + col].Value = "Unit Price";
                                    worksheet.Cells[7, 10 + col].Value = "Disc %";
                                    worksheet.Cells[7, 11 + col].Value = "Final Unit Price";
                                    worksheet.Column(11 + col).Width = 15;
                                    worksheet.Cells[7, 12 + col].Value = "Total Price";
                                    worksheet.Column(12 + col).Width = 20;
                                }

                                var supReply = res.GroupingPackageSuppliersPrices.Where(x => x.BoqResourceId == res.ResourceSeq && x.SupplierName == suplier.ToString()).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).FirstOrDefault();
                                if (supReply != null)
                                {
                                    worksheet.Cells[row, 7 + col].Value = (supReply.AssignedQty) == null ? "" : supReply.AssignedQty;
                                    worksheet.Cells[row, 7 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 8 + col].Value = (supReply.Qty) == null ? "" : supReply.Qty;
                                    worksheet.Cells[row, 8 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 9 + col].Value = (supReply.UnitPrice) == null ? "" : supReply.UnitPrice * supReply.ExchRateNow;
                                    worksheet.Cells[row, 9 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 10 + col].Value = supReply.Discount;
                                    worksheet.Cells[row, 11 + col].Value = (supReply.UPriceAfterDiscount) == null ? "" : supReply.UPriceAfterDiscount * supReply.ExchRateNow;
                                    worksheet.Cells[row, 11 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row ,12 + col].Value =  supReply.Qty * supReply.UPriceAfterDiscount * supReply.ExchRateNow; //(supReply.TotalPrice) == null ? "" :
                                    worksheet.Cells[row, 12 + col].Style.Numberformat.Format = "#,##0.0";
                                }
                                col = col + 6;
                            }
                            row++;
                        }
                        //    row++;
                        //}
                    }

                    //Total Price of C : label under Description, SUBTOTAL of the rows above
                    int cEndRow = row - 1;
                    if (cEndRow >= cStartRow)
                    {
                        worksheet.Cells[row, 2].Value = string.IsNullOrWhiteSpace(levelC.C_Description) ? "Total :" : "Total : " + levelC.C_Description;
                        var cSumCols = new List<int> { 6 };
                        for (int si = 0; si < suppliers.Count; si++) cSumCols.Add(12 + si * 6);
                        WriteComparisonTotalRow(worksheet, row, cStartRow, cEndRow, 6 + suppliers.Count * 6, cSumCols, false);
                        row++;
                    }
                }

                //Grand Total : ACC budget and every supplier
                //(SUBTOTAL over all data rows; the C "Total" SUBTOTAL rows are ignored automatically)
                int lastCol = 6 + suppliers.Count * 6;
                int lastTableRow = row - 1;
                if (levels.Count > 0 && row > 9)
                {
                    worksheet.Cells[row, 2].Value = "Grand Total :";
                    var gSumCols = new List<int> { 6 };
                    for (int si = 0; si < suppliers.Count; si++) gSumCols.Add(12 + si * 6);
                    WriteComparisonTotalRow(worksheet, row, 9, row - 1, lastCol, gSumCols, true);
                    lastTableRow = row;
                    row++;
                }

                //Commercial Conditions
                row++;
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x => new { x.CondDesc,x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond = p.AccCond
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 6;
                        }
                        row++;
                    }
                }


                //Technical Conditions
                row++;
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc, x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 6;
                        }
                        row++;
                    }
                }


                ApplyComparisonSheetFormatting(worksheet, lastCol, lastTableRow, 4, 6, 0, 0, 7, suppliers.Count);

                xlPackage.Save();
                stream.Position = 0;
                string excelName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                //string path = @"C:\App\";

                //if (!Directory.Exists(path))
                //{
                //    Directory.CreateDirectory(path);
                //}
                //string FullPath = path + excelName;
                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");

                if (File.Exists(excelName))
                    File.Delete(excelName);
                
                xlPackage.SaveAs(excelName);

                if (Pdf)
                {
                    string pdfName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.pdf";
                    pdfName = pdfName.Replace("/", "-");
                    pdfName = pdfName.Replace("&", "-");

                    if (File.Exists(pdfName))
                        File.Delete(pdfName);

                    ExportExcelToPdf(excelName,pdfName);

                    return pdfName;
                }
                else
                {
                    return excelName;
                }

            }
        }

        public string GetComparisonSheetByBoq_Excel(int packageId, SearchInput input, List<boqPackageList> boqPackageList, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn, string C, bool Pdf)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<C> levels = GetComparisonSheetByBoq(packageId, input,0, CostConn,C);

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>(); 

            //BOQ SN (tblOriginalBoq_vd.RefNumber) per BOQ item, shown in column B of the export
            var boqItemCodes = levels.SelectMany(l => l.GroupingLevels).SelectMany(g => g.Items)
                .Where(i => !string.IsNullOrEmpty(i.ItemO)).Select(i => i.ItemO).Distinct().ToList();
            var boqRefNumbers = _context.TblOriginalBoqVds
                .Where(o => boqItemCodes.Contains(o.ItemO))
                .Select(o => new { o.ItemO, o.RefNumber })
                .ToList()
                .GroupBy(o => o.ItemO)
                .ToDictionary(gr => gr.Key, gr => gr.Select(o => o.RefNumber).FirstOrDefault(r => !string.IsNullOrEmpty(r)) ?? "");
            var boqSnByRow = new Dictionary<int, string>();

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("BOQ Comparison");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = false; // allow resize / filter / freeze / copy

                int row=0, j, c;

                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Comparison Sheet";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[5, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[5, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["D6:F6"].Merge = true;
                worksheet.Cells[6, 4].Value = "ACC budget";
                worksheet.Cells[6, 4].Style.Font.Bold = true;
                worksheet.Cells[6, 4].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["G6:H6"].Merge = true;
                worksheet.Cells[6, 7].Value = "Quotation";
                worksheet.Cells[6, 7].Style.Font.Bold = true;
                worksheet.Cells[6, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                //worksheet.Column(4).Width = 30;

                row = 9;
                foreach (var levelC in levels)
                {
                    int cStartRow = row;
                    foreach (var g in levelC.GroupingLevels)
                    {
                        if (g.Items.Count > 0)
                        {
                            GroupingBoqModel item1 = g.Items.First();

                            GroupingPackageSupplierPriceModel supItem = item1.GroupingPackageSuppliersPrices.First();
                            //string boq = sup.BoqItemO;

                            var SupList = item1.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                            //var SupList = lst.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();

                            int col = 9;
                            int m = 9;
                            foreach (var l in SupList)
                            {
                                worksheet.Cells[6, m].Value = l.SupplierName == "Ideal" ? l.SupplierName : l.SupplierName + " " + DateTime.Parse(l.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                                worksheet.Cells[6, m].Style.Font.Bold = true;
                                worksheet.Columns[m].Style.WrapText = true;
                                worksheet.Column(m).AutoFit();
                                worksheet.Cells[6, m].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                                worksheet.Cells[6, m, 6, m + 5].Merge = true;
                                m = m + 6;
                                if (!suppliers.Contains(l.SupplierName))
                                    suppliers.Add(l.SupplierName.ToString());

                                col++;
                            }
                        }

                        //row = 7;
                        worksheet.Cells[7, 1].Value = "BOQ Ref";
                        worksheet.Cells[7, 2].Value = "Description";
                        worksheet.Column(2).Width = 70;
                        worksheet.Columns[2].Style.WrapText = true;
                        //worksheet.Column(2).AutoFit();
                        worksheet.Cells[7, 3].Value = "Unit";
                        worksheet.Cells[7, 4].Value = "Final Qty";
                        worksheet.Cells[7, 5].Value = "Unit Price";
                        worksheet.Cells[7, 6].Value = "Total Price";

                        worksheet.Cells[7, 7].Value = "Quot. Qty";
                        worksheet.Cells[7, 8].Value = "Total Price";

                        worksheet.Cells[7, 1].EntireRow.Style.Font.Bold = true;
                        worksheet.Cells[7, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                        //row = 9;
                        j = 0;
                        foreach (var item in g.Items)
                        {
                            var lst = item.GroupingPackageSuppliersPrices.OrderByDescending(s => s.GroupId).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                            foreach (var sup in item.GroupingPackageSuppliersPrices)
                            {
                                worksheet.Cells[row, 1].Value = j++;
                                worksheet.Column(2).Width = 70;
                                worksheet.Cells[row, 1].Value = (item.ItemO) == null ? "" : item.ItemO;
                                boqSnByRow[row] = (item.ItemO != null && boqRefNumbers.TryGetValue(item.ItemO, out var boqSn)) ? boqSn : "";
                                worksheet.Cells[row, 2].Value = (item.DescriptionO) == null ? "" : item.DescriptionO;
                                worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                                worksheet.Columns[2].Style.WrapText = true;
                                worksheet.Cells[row, 3].Value = (item.Unit) == null ? "" : item.Unit;
                                worksheet.Cells[row, 4].Value = (item.Qty) == null ? "" : item.Qty;
                                worksheet.Cells[row, 5].Value = (item.UnitPrice) == null ? "" : item.UnitPrice;
                                worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 6].Value = (item.TotalPrice) == null ? "" : item.TotalPrice;
                                worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 7].Value = (item.QuotationQty) == null ? "" : item.QuotationQty;
                                worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 8].Value = (item.QuotationAmt) == null ? "" : item.QuotationAmt;
                                worksheet.Cells[row, 8].Style.Numberformat.Format = "#,##0.0";

                                var quotQty = item.QuotationQty;

                                int col = 0;
                                foreach (var suplier in suppliers)
                                {
                                    var v = worksheet.Cells[7, 9 + col].Value;
                                    if (v == null)
                                    {
                                        worksheet.Cells[7, 9 + col].Value = "Assigned Qty";
                                        worksheet.Cells[7, 10 + col].Value = "Supp. Qty";
                                        worksheet.Cells[7, 11 + col].Value = "Unit Price";
                                        worksheet.Cells[7, 12 + col].Value = "Disc %";
                                        worksheet.Cells[7, 13 + col].Value = "Final Unit Price";
                                        worksheet.Cells[7, 14 + col].Value = "Total Price";
                                        worksheet.Column(14 + col).Width = 20;
                                    }

                                    var supReply = item.GroupingPackageSuppliersPrices.Where(x => x.BoqItemO == sup.BoqItemO && x.SupplierName == suplier.ToString()).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).FirstOrDefault();
                                    if (supReply != null)
                                    {
                                        worksheet.Cells[row, 9 + col].Value = (supReply.AssignedQty) == null ? "" : supReply.AssignedQty;
                                        worksheet.Cells[row, 9 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 10 + col].Value = (supReply.Qty) == null ? "" : supReply.Qty;
                                        worksheet.Cells[row, 10 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 11 + col].Value = (supReply.UnitPrice) == null ? "" : supReply.OriginalCurrencyPrice * supReply.ExchRateNow;
                                        worksheet.Cells[row, 11 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 12 + col].Value = (supReply.Discount) == null ? "" : supReply.Discount;
                                        worksheet.Cells[row, 13 + col].Value = (supReply.UPriceAfterDiscount) == null ? "" : (double)(supReply.UPriceAfterDiscount * supReply.ExchRateNow);
                                        worksheet.Cells[row, 13 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 14 + col].Value = supReply.Qty * supReply.UPriceAfterDiscount * supReply.ExchRateNow; //(supReply.TotalPrice) == null ? "" : supReply.TotalPrice; 
                                        worksheet.Cells[row, 14 + col].Style.Numberformat.Format = "#,##0.0";

                                        worksheet.Cells[row, 14 + col].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                                        worksheet.Cells[row, 14 + col].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                                    }
                                    col = col + 6;
                                }
                            }
                            row++;
                        }
                        //row++;
                    }

                    //Total Price of C : label under Description, SUBTOTAL of the rows above
                    //(budget, quotation and every supplier Total Price column)
                    int cEndRow = row - 1;
                    if (cEndRow >= cStartRow)
                    {
                        worksheet.Cells[row, 2].Value = string.IsNullOrWhiteSpace(levelC.C_Description) ? "Total :" : "Total : " + levelC.C_Description;
                        var cSumCols = new List<int> { 6, 8 };
                        for (int si = 0; si < suppliers.Count; si++) cSumCols.Add(14 + si * 6);
                        WriteComparisonTotalRow(worksheet, row, cStartRow, cEndRow, 8 + suppliers.Count * 6, cSumCols, false);
                        row++;
                    }

                }

                //Grand Total : ACC budget, Quotation and every supplier
                //(SUBTOTAL over all data rows; the C "Total" SUBTOTAL rows are ignored automatically)
                int lastCol = 8 + suppliers.Count * 6;
                int lastTableRow = row - 1;
                if (levels.Count > 0 && row > 9)
                {
                    worksheet.Cells[row, 2].Value = "Grand Total :";
                    var gSumCols = new List<int> { 6, 8 };
                    for (int si = 0; si < suppliers.Count; si++) gSumCols.Add(14 + si * 6);
                    WriteComparisonTotalRow(worksheet, row, 9, row - 1, lastCol, gSumCols, true);
                    lastTableRow = row;
                    row++;
                }


                //Commercial Conditions
                row++;
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x => new { x.CondDesc ,x.AccCond})
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 9;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 6;
                        }
                        row++;
                    }
                }

                //Technical Conditions
                row++;
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc,x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 9;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 6;
                        }
                        row++;
                    }
                }


                //Insert "BOQ SN" as column B (everything from column B onwards shifts one column right;
                //EPPlus shifts merged cells and the SUBTOTAL formulas with it)
                worksheet.InsertColumn(2, 1);
                worksheet.Cells[7, 2].Value = "BOQ SN";
                for (int r = 8; r <= lastTableRow; r++)
                {
                    worksheet.Cells[r, 2].StyleID = worksheet.Cells[r, 1].StyleID;
                    if (boqSnByRow.TryGetValue(r, out var sn))
                        worksheet.Cells[r, 2].Value = sn;
                }
                worksheet.Column(2).Width = 14;
                worksheet.Column(2).Style.WrapText = false;
                worksheet.Column(3).Width = 70;
                lastCol++;

                ApplyComparisonSheetFormatting(worksheet, lastCol, lastTableRow, 5, 7, 8, 9, 10, suppliers.Count, 4);

                xlPackage.Save();
                stream.Position = 0;
                string excelName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                //string path = @"C:\App\";

                //if (!Directory.Exists(path))
                //{
                //    Directory.CreateDirectory(path);
                //}
                //string FullPath = path + excelName;

                if (File.Exists(excelName))
                    File.Delete(excelName);

                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");
                xlPackage.SaveAs(excelName);


                if (Pdf)
                {
                    string pdfName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.pdf";
                    pdfName = pdfName.Replace("/", "-");
                    pdfName = pdfName.Replace("&", "-");

                    if (File.Exists(pdfName))
                        File.Delete(pdfName);
                    ExportExcelToPdf(excelName, pdfName);

                    return pdfName;
                }
                else
                {
                    return excelName;
                }

            }
        }


        // ── Comparison sheet Excel helpers ──────────────────────────────────────

        private static readonly string[] ComparisonSupplierColors =
            { "#2E75B6", "#E36C09", "#375623", "#7030A0", "#C00000", "#1F7391", "#833C00", "#215868" };

        /// <summary>
        /// Writes a Total / Grand Total row: SUBTOTAL(9, ...) formulas for the given columns
        /// (so totals follow Excel filters and ignore nested SUBTOTAL rows), bold text and a fill colour.
        /// </summary>
        private static void WriteComparisonTotalRow(OfficeOpenXml.ExcelWorksheet ws, int row, int fromRow, int toRow, int lastCol, IEnumerable<int> sumCols, bool grand)
        {
            foreach (var col in sumCols)
            {
                ws.Cells[row, col].Formula = $"SUBTOTAL(9,{ws.Cells[fromRow, col, toRow, col].Address})";
                ws.Cells[row, col].Style.Numberformat.Format = "#,##0";
            }

            var rng = ws.Cells[row, 1, row, lastCol];
            rng.Style.Font.Bold = true;
            rng.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            rng.Style.Fill.BackgroundColor.SetColor(System.Drawing.ColorTranslator.FromHtml(grand ? "#FFE699" : "#E2EFDA"));
            rng.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            rng.Style.Border.Bottom.Style = grand ? OfficeOpenXml.Style.ExcelBorderStyle.Double : OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            ws.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
            ws.Cells[row, 2].Style.WrapText = true;
        }

        /// <summary>
        /// Header colours, frozen panes, auto-filter and formula calculation for the comparison sheets.
        /// The sheet is left unprotected so users can resize, filter, freeze and copy.
        /// </summary>
        private static void ApplyComparisonSheetFormatting(OfficeOpenXml.ExcelWorksheet ws, int lastCol, int lastTableRow,
            int budgetFrom, int budgetTo, int quotFrom, int quotTo, int supFirstCol, int supCount, int freezeCol = 3)
        {
            if (lastCol < 2) lastCol = 2;

            // Row 6 (group headers) + row 7 (column headers)
            var head = ws.Cells[6, 1, 7, lastCol];
            head.Style.Font.Bold = true;
            head.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            head.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            head.Style.WrapText = true;
            head.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            head.Style.Fill.BackgroundColor.SetColor(System.Drawing.ColorTranslator.FromHtml("#D9E1F2"));
            head.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            head.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            head.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            head.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            void GroupFill(int from, int to, string color)
            {
                if (from <= 0 || to < from) return;
                var g = ws.Cells[6, from, 6, to];
                g.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                g.Style.Fill.BackgroundColor.SetColor(System.Drawing.ColorTranslator.FromHtml(color));
                g.Style.Font.Color.SetColor(System.Drawing.Color.White);
            }
            GroupFill(budgetFrom, budgetTo, "#1F6B3A");
            GroupFill(quotFrom, quotTo, "#5B4B8A");
            for (int s = 0; s < supCount; s++)
                GroupFill(supFirstCol + s * 6, supFirstCol + s * 6 + 5, ComparisonSupplierColors[s % ComparisonSupplierColors.Length]);
            ws.Row(7).Height = 32;

            // Freeze the header rows and the No / Description columns
            ws.View.FreezePanes(8, freezeCol);

            // Auto-filter on the column header row
            if (lastTableRow > 7)
                ws.Cells[7, 1, lastTableRow, lastCol].AutoFilter = true;

            // Cache formula results so totals show even before Excel recalculates (and for the PDF export)
            ws.Calculate();
        }

        private static void ApplyMaximumPriceToMissingSuppliers(
            List<GroupingPackageSupplierPriceModel> supplierPrices)
        {
            if (supplierPrices == null || supplierPrices.Count == 0)
                return;

            var realSuppliers = supplierPrices
                .Where(x => x != null &&
                            x.SupplierId != 0 &&
                            !string.Equals(x.SupplierName, "Ideal", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var pricedSuppliers = realSuppliers
                .Where(x => x.IsExcluded != true &&
                            (x.UPriceAfterDiscount ?? 0) > 0)
                .ToList();

            if (pricedSuppliers.Count == 0)
                return;

            double maximumFinalUnitPrice = pricedSuppliers
                .Max(x => Convert.ToDouble(x.UPriceAfterDiscount ?? 0));

            // Name of the supplier(s) that gave this maximum price (shown in the grid tooltip)
            string maximumPriceSupplier = string.Join(", ", pricedSuppliers
                .Where(x => Convert.ToDouble(x.UPriceAfterDiscount ?? 0) == maximumFinalUnitPrice)
                .Select(x => x.SupplierName)
                .Distinct());

            foreach (var supplier in realSuppliers)
            {
                if (supplier.IsExcluded == true)
                    continue;

                double currentFinalUnitPrice =
                    Convert.ToDouble(supplier.UPriceAfterDiscount ?? 0);

                if (currentFinalUnitPrice > 0)
                {
                    supplier.IsCalculatedPrice = false;
                    supplier.CalculatedFromSupplier = null;
                    continue;
                }

                supplier.UPriceAfterDiscount = maximumFinalUnitPrice;
                supplier.UnitPrice = maximumFinalUnitPrice;
                supplier.TotalPrice =
                    Convert.ToDouble(supplier.Qty ?? 0) *
                    maximumFinalUnitPrice *
                    Convert.ToDouble(supplier.ExchRateNow ?? 1);
                supplier.IsCalculatedPrice = true;
                supplier.CalculatedFromSupplier = maximumPriceSupplier;
            }
        }

        private static void RefreshSupplierCTotals(List<C> comparison)
        {
            if (comparison == null)
                return;

            foreach (var cItem in comparison)
            {
                if (cItem?.GroupingSupplierC_Prices == null)
                    continue;

                var supplierRows = (cItem.GroupingLevels ?? new List<GroupingLevelModel>())
                    .SelectMany(level => level.Items ?? new List<GroupingBoqModel>())
                    .SelectMany(item => item.GroupingPackageSuppliersPrices ??
                                        new List<GroupingPackageSupplierPriceModel>())
                    .Where(price => price.SupplierId != 0 &&
                                    !string.Equals(price.SupplierName, "Ideal", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var supplierTotal in cItem.GroupingSupplierC_Prices
                             .Where(x => !string.Equals(x.SupplierName, "Ideal", StringComparison.OrdinalIgnoreCase)))
                {
                    supplierTotal.TotalPrice = supplierRows
                        .Where(x => x.SupplierName == supplierTotal.SupplierName)
                        .Sum(x => x.TotalPrice ?? 0);
                }
            }
        }



        public string ExportExcelToPdf(string excelName, string pdfName)
        {
            using (ExcelEngine excelEngine = new ExcelEngine())
            {
                IApplication application = excelEngine.Excel;
                application.DefaultVersion = ExcelVersion.Xlsx;

                // Open the Excel file
                FileStream excelStream = new FileStream(excelName, FileMode.Open, FileAccess.Read);
                IWorkbook workbook = application.Workbooks.Open(excelStream);
                IWorksheet sheet = workbook.Worksheets[0];

                // Set up page orientation in Excel
                sheet.PageSetup.Orientation = ExcelPageOrientation.Landscape;

                // Set A3 page size (this sets the paper size for the Excel sheet)
                sheet.PageSetup.PaperSize = ExcelPaperSize.A3ExtraPaper;

                // Initialize XlsIORenderer settings
                XlsIORendererSettings settings = new XlsIORendererSettings();
                settings.LayoutOptions = LayoutOptions.FitAllColumnsOnOnePage;

                // Initialize XlsIO renderer
                XlsIORenderer renderer = new XlsIORenderer();

                // Convert Excel document to PDF
                PdfDocument pdfDocument = renderer.ConvertToPDF(workbook, settings);

                // Set PDF page orientation if needed
                pdfDocument.PageSettings.Orientation = PdfPageOrientation.Landscape;

                // Set PDF page size to A3
                pdfDocument.PageSettings.Size = PdfPageSize.A3;

                // Save the PDF document
                Stream stream = new FileStream(pdfName, FileMode.Create, FileAccess.ReadWrite);
                pdfDocument.Save(stream);

                excelStream.Dispose();
                stream.Dispose();
            }

            //using (ExcelEngine excelEngine = new ExcelEngine())
            //{
            //    //Initialize IApplication.
            //    IApplication application = excelEngine.Excel;
            //    //Set the default version as Xlsx.
            //    application.DefaultVersion = ExcelVersion.Xlsx;
            //    //Load an existing workbook into IWorkbook.
            //    FileStream excelStream = new FileStream(fileStream, FileMode.Open, FileAccess.Read);
            //    IWorkbook workbook = application.Workbooks.Open(excelStream);
            //    //Initialize XlsIO renderer
            //    XlsIORenderer renderer = new XlsIORenderer();
            //    //Initialize PDF document
            //    //using (var pdfDocument = new PdfDocument())
            //    //{
            //    //Convert Excel document into PDF document
            //    PdfDocument pdfDocumentt = renderer.ConvertToPDF(workbook);
            //    //Save the PDF document to stream.
            //    Stream stream = new FileStream("Output.pdf", FileMode.Create, FileAccess.ReadWrite);
            //    pdfDocumentt.Save(stream);
            //    //}
            //}

            return "";
        }

        public string GetComparisonSheetResourcesByGroup_Excel(int packageId, SearchInput input, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<GroupingBoqGroupModel> items = GetComparisonSheetBoqByGroup(packageId, input, CostConn);

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>(); ;

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("Recap");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = true;

                int row, j, c;

                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Comparison Sheet";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[6, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[6, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells[6, 4].Value = "ACC budget";
                worksheet.Cells[6, 4].Style.Font.Bold = true;
                worksheet.Cells[6, 4].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["E6:F6"].Merge = true;
                worksheet.Cells[6, 5].Value = "ACC budget breakdown";
                worksheet.Cells[6, 5].Style.Font.Bold = true;
                worksheet.Cells[6, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Column(5).Width = 20;

                if (items.Count > 0)
                {
                    GroupingBoqGroupModel item1 = items.First();
                    GroupingPackageSupplierPriceModel sup = item1.GroupingPackageSuppliersPrices.First();
                    string boq = sup.BoqItemO;

                    var lst = item1.GroupingPackageSuppliersPrices.Where(x => x.BoqItemO == boq).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                    var lst1 = lst.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();

                    int col = 7;
                    foreach (var l in lst1)
                    {
                        worksheet.Cells[6, col].Value = l.SupplierName == "Ideal" ? l.SupplierName : l.SupplierName + " " + DateTime.Parse(l.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                        worksheet.Cells[6, col].Style.Font.Bold = true;
                        worksheet.Columns[col].Style.WrapText = true;
                        worksheet.Column(col).AutoFit();

                        if (!suppliers.Contains(l.SupplierName))
                            suppliers.Add(l.SupplierName.ToString());

                        col++;
                    }
                }

                row = 7;
                worksheet.Cells[row, 1].Value = "No";
                worksheet.Cells[row, 2].Value = "Description";
                worksheet.Column(2).Width = 70;
                worksheet.Columns[2].Style.WrapText = true;
                //worksheet.Column(2).AutoFit();
                worksheet.Cells[row, 3].Value = "Qty";
                worksheet.Cells[row, 4].Value = "Total";
                worksheet.Cells[row, 5].Value = "Material";
                worksheet.Cells[row, 6].Value = "Workmanship";

                worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                worksheet.Cells[row, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                row = 8;
                j = 0;
                foreach (var item in items)
                {
                    var lst = item.GroupingPackageSuppliersPrices.OrderByDescending(s => s.GroupId).OrderByDescending(s => s.BoqItemO).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                    foreach (var sup in item.GroupingPackageSuppliersPrices)
                    {
                        worksheet.Cells[row, 1].Value = j++;
                        worksheet.Column(2).Width = 70;
                        worksheet.Cells[row, 2].Value = (item.Name) == null ? "" : item.Name;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        worksheet.Columns[2].Style.WrapText = true;
                        worksheet.Cells[row, 3].Value = (sup.Qty) == null ? "" : sup.Qty;
                        worksheet.Cells[row, 4].Value = (item.TotalPrice) == null ? "" : item.TotalPrice;

                        var supList = item.GroupingPackageSuppliersPrices.Where(x => x.BoqItemO == sup.BoqItemO).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                        c = 0;
                        foreach (var s in supList)
                        {
                            worksheet.Cells[row, 7 + c++].Value = (s.TotalPrice) == null ? "" : s.TotalPrice;
                        }
                    }
                    row++;
                }

                row++;

                //Commercial Conditions
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x => new { x.CondDesc })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 1;
                        }
                        row++;
                    }
                }

                row++;

                //Technical Conditions
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 1;
                        }
                        row++;
                    }
                }


                xlPackage.Save();
                stream.Position = 0;
                string excelName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                //string path = @"C:\App\";

                //if (!Directory.Exists(path))
                //{
                //    Directory.CreateDirectory(path);
                //}
                //string FullPath = path + excelName;

                if (File.Exists(excelName))
                    File.Delete(excelName);

                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");

                xlPackage.SaveAs(excelName);

                return excelName;
            }
        }
  
        public string GetComparisonSheetBoqByGroup_Excel(int packageId, SearchInput input, List<boqPackageList> boqPackageList, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<GroupingBoqGroupModel> items = GetComparisonSheetBoqByGroup(packageId, input, CostConn);

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>(); ;

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("Recap");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = false;

                int row, j,c;
   
                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Comparison Sheet";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[6, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[6, 50].Style.HorizontalAlignment =OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells[6, 4].Value = "ACC budget";
                worksheet.Cells[6, 4].Style.Font.Bold = true;
                worksheet.Cells[6, 4].Style.HorizontalAlignment=OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["E6:F6"].Merge = true;
                worksheet.Cells[6, 5].Value = "ACC budget breakdown";
                worksheet.Cells[6, 5].Style.Font.Bold = true;
                worksheet.Cells[6, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Column(5).Width = 20;

                if (items.Count > 0)
                {
                    GroupingBoqGroupModel item1 = items.First();                  
                    GroupingPackageSupplierPriceModel sup = item1.GroupingPackageSuppliersPrices.First();
                    //string boq = sup.BoqItemO;

                    var Suplist = item1.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                    //var lst1 =lst.OrderByDescending(s => s.SupplierName).OrderByDescending(s=>s.LastRevisionDate).ToList();

                    int col = 7;
                    foreach (var l in Suplist)
                    {
                        worksheet.Cells[6, col].Value = l.SupplierName == "Ideal" ? l.SupplierName : l.SupplierName + " " + DateTime.Parse(l.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                        worksheet.Cells[6, col].Style.Font.Bold = true;
                        worksheet.Columns[col].Style.WrapText = true;
                        worksheet.Column(col).AutoFit();

                        if (!suppliers.Contains(l.SupplierName))    
                          suppliers.Add(l.SupplierName.ToString());

                        col++;
                    }
                }

                row = 7;
                worksheet.Cells[row, 1].Value = "No";
                worksheet.Cells[row, 2].Value = "Description";
                worksheet.Column(2).Width = 70;
                worksheet.Columns[2].Style.WrapText = true;
                //worksheet.Column(2).AutoFit();
                worksheet.Cells[row, 3].Value = "Qty";
                worksheet.Cells[row, 4].Value = "Total";
                worksheet.Cells[row, 5].Value = "Material";
                worksheet.Cells[row, 6].Value = "Workmanship";

                worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                worksheet.Cells[row, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                row = 8;
                j = 1;
                foreach(var item in items)
                {
                    worksheet.Cells[row, 1].Value = j++;
                    worksheet.Cells[row, 2].Value = (item.Name) == null ? "" : item.Name;
                    worksheet.Column(2).Width = 70;
                    worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Columns[2].Style.WrapText = true;

                    worksheet.Cells[row, 3].Value = (item.TotalQty) == null ? "" : item.TotalQty;
                    worksheet.Cells[row, 4].Value = (item.TotalPrice) == null ? "" : item.TotalPrice;

                    var lst = item.GroupingPackageSuppliersPrices.OrderByDescending(s => s.GroupId).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                    foreach (var sup in item.GroupingPackageSuppliersPrices)
                    {                          
                        var supList = item.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                        c = 0;
                        foreach (var s in supList)
                        {
                            worksheet.Cells[row, 7+c++].Value = (s.TotalPrice) == null ? "" : s.TotalPrice;
                        }                     
                    }
                    row++;
                }

                row++;

                //Commercial Conditions
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x =>new {x.CondDesc})
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpConditionsReply
                {
                    CondId=p.CondId,
                    CondDesc = p.CondDesc             
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId==reply.CondId).FirstOrDefault();
                            if (supReply!= null) 
                              worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 1;
                        }
                        row++;
                    }
                }

                row++;

                //Technical Conditions
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 1;
                        }
                        row++;
                    }
                }


                xlPackage.Save();
                stream.Position = 0;
                string excelName = $" {ProjectName}-{PackageName}-Comparison-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                //string path = @"C:\App\";

                //if (!Directory.Exists(path))
                //{
                //    Directory.CreateDirectory(path);
                //}
                //string FullPath = path + excelName;

                if (File.Exists(excelName))
                    File.Delete(excelName);

                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");

                xlPackage.SaveAs(excelName);

                return excelName;
            }
        }

        public byte checkByBoq(int packageId,string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var packageSupp = _context.TblSupplierPackages.Where(x => x.SpPackageId == packageId).FirstOrDefault();
            return (byte)((packageSupp.SpByBoq == null) ? 0 : packageSupp.SpByBoq);            
        }

        public List<string> GenerateSuppliersContracts_Excel(int packageId, SearchInput input, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn, string C)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<GroupingBoqModel> items;
            List<string> excelList = new List<string>();

            byte byBoq = checkByBoq(packageId, CostConn);

            var supList = (from b in _mdbContext.TblSuppliers
                           select b).ToList();

            var querySupp = (from sup in supList
                             join a in _context.TblSupplierPackages on sup.SupCode equals  a.SpSupplierId
                             join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                             join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                             where (a.SpPackageId == packageId && b.PrRevNo == 0 && c.RdPriceOrigCurrency > 0)
                             group sup by sup.SupCode into s
                             select new GroupingPackageSupplierPriceModel
                             {
                                 SupplierId = s.Key
                             }).ToList();

            foreach (var sup in querySupp)
            {
                if (byBoq == 1)
                    excelList.Add(GenerateSupplierContract_BOQ_Excel(packageId, sup.SupplierId, input, comcondRepLst, techcondRepLst,  CostConn,C));
                else
                    excelList.Add(GenerateSupplierContract_Excel(packageId, sup.SupplierId, input, comcondRepLst, techcondRepLst,  CostConn,C));
            }

            return excelList;
        }

        public string GenerateSupplierContract_BOQ_Excel(int packageId,int supId, SearchInput input, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn, string C)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<C> levels = GetComparisonSheetByBoq(packageId, input, supId,  CostConn,C);

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>();

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("Sheet1");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = true;

                int row=0, j, c;

                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Offer Summary";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[5, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[5, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["E6:F6"].Merge = true;
                worksheet.Cells[6, 5].Value = "ACC budget";
                worksheet.Cells[6, 5].Style.Font.Bold = true;
                worksheet.Cells[6, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                //worksheet.Column(5).Width = 20;

                worksheet.Cells["G6:H6"].Merge = true;
                worksheet.Cells[6, 7].Value = "Quotation";
                worksheet.Cells[6, 7].Style.Font.Bold = true;
                worksheet.Cells[6, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                row = 9;
                foreach (var levelC in levels)
                {

                    foreach (var g in levelC.GroupingLevels)
                    {
                        if (g.Items.Count > 0)
                        {
                            GroupingBoqModel item1 = g.Items.First();
                            GroupingPackageSupplierPriceModel supItem = item1.GroupingPackageSuppliersPrices.First();
                            //string boq = sup.BoqItemO;

                            var SupList = item1.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                            //var SupList = lst.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();

                            int col = 9;
                            int m = 9;
                            foreach (var supplier in SupList)
                            {
                                worksheet.Cells[6, m].Value = supplier.SupplierName == "Ideal" ? supplier.SupplierName : supplier.SupplierName + " " + DateTime.Parse(supplier.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                                worksheet.Cells[6, m].Style.Font.Bold = true;
                                worksheet.Columns[m].Style.WrapText = true;
                                worksheet.Column(m).AutoFit();
                                worksheet.Cells[6, m].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                                worksheet.Cells[6, m, 6, m + 4].Merge = true;
                                m = m + 5;
                                if (!suppliers.Contains(supplier.SupplierName))
                                    suppliers.Add(supplier.SupplierName.ToString());

                                col++;
                            }
                        }

                        //row = 7;
                        worksheet.Cells[7, 1].Value = "No";
                        worksheet.Cells[7, 2].Value = "Description";
                        worksheet.Column(2).Width = 70;
                        worksheet.Columns[2].Style.WrapText = true;
                        //worksheet.Column(2).AutoFit();
                        worksheet.Cells[7, 3].Value = "Unit";
                        worksheet.Cells[7, 4].Value = "Final Qty";
                        worksheet.Cells[7, 5].Value = "Unit Price";
                        worksheet.Cells[7, 6].Value = "Total Price";

                        worksheet.Cells[7, 7].Value = "Quot. Qty";
                        worksheet.Cells[7, 8].Value = "Total Price";
                        worksheet.Column(8).Width = 20;
                        worksheet.Cells[7, 1].EntireRow.Style.Font.Bold = true;
                        worksheet.Cells[7, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                        //row = 9;
                        //row++;
                        j = 0;

                        foreach (var item in g.Items)
                        {
                            var lst = item.GroupingPackageSuppliersPrices.OrderByDescending(s => s.GroupId).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();
                            foreach (var sup in item.GroupingPackageSuppliersPrices)
                            {
                                worksheet.Cells[row, 1].Value = j++;
                                worksheet.Column(2).Width = 70;
                                worksheet.Cells[row, 1].Value = (item.ItemO) == null ? "" : item.ItemO;
                                worksheet.Cells[row, 2].Value = (item.DescriptionO) == null ? "" : item.DescriptionO;
                                worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                                worksheet.Columns[2].Style.WrapText = true;
                                worksheet.Cells[row, 3].Value = (item.Unit) == null ? "" : item.Unit;
                                worksheet.Cells[row, 4].Value = (item.Qty) == null ? "" : item.Qty;
                                worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 5].Value = (item.UnitPrice) == null ? "" : item.UnitPrice;
                                worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 6].Value = (item.TotalPrice) == null ? "" : item.TotalPrice;
                                worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 7].Value = (item.QuotationQty) == null ? "" : item.QuotationQty;
                                worksheet.Cells[row, 7].Style.Numberformat.Format = "#,##0.0";
                                worksheet.Cells[row, 8].Value = (item.QuotationAmt) == null ? "" : item.QuotationAmt;
                                worksheet.Cells[row, 8].Style.Numberformat.Format = "#,##0.0";

                                int col = 0;
                                foreach (var suplier in suppliers)
                                {
                                    var v = worksheet.Cells[7, 9 + col].Value;
                                    if (v == null)
                                    {
                                        worksheet.Cells[7, 9 + col].Value = "Assigned Qty";
                                        worksheet.Cells[7, 10 + col].Value = "Supp. Qty";
                                        worksheet.Cells[7, 11 + col].Value = "Unit Price";
                                        worksheet.Cells[7, 12 + col].Value = "Disc %";
                                        worksheet.Cells[7, 13 + col].Value = "Final Unit Price";
                                        worksheet.Column(13 + col).Width = 15;
                                        worksheet.Cells[7, 14 + col].Value = "Total Price";
                                        worksheet.Column(14 + col).Width = 20;
                                    }

                                    var supReply = item.GroupingPackageSuppliersPrices.Where(x => x.BoqItemO == sup.BoqItemO && x.SupplierName == suplier.ToString()).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).FirstOrDefault();
                                    if (supReply != null)
                                    {
                                        worksheet.Cells[row, 9 + col].Value = (supReply.AssignedQty) == null ? "" : supReply.AssignedQty;
                                        worksheet.Cells[row, 9 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 10 + col].Value = (supReply.Qty) == null ? "" : supReply.Qty;
                                        worksheet.Cells[row, 10 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 11 + col].Value = (supReply.UnitPrice) == null ? "" : supReply.OriginalCurrencyPrice * supReply.ExchRateNow;
                                        worksheet.Cells[row, 11 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 12 + col].Value = (supReply.Discount) == null ? "" : supReply.Discount;
                                        //worksheet.Cells[row, 12 + col].Style.Numberformat.Format = "#,##0.0";
                                        worksheet.Cells[row, 13 + col].Value = (supReply.UPriceAfterDiscount) == null ? "" : supReply.UPriceAfterDiscount * supReply.ExchRateNow;
                                        worksheet.Cells[row, 14 + col].Value = supReply.Qty * supReply.UPriceAfterDiscount * supReply.ExchRateNow; //(supReply.TotalPrice) == null ? "" : supReply.TotalPrice;
                                        worksheet.Cells[row, 14 + col].Style.Numberformat.Format = "#,##0.0";
                                    }
                                    col = col + 6;
                                }
                            }
                            row++;
                        }
                        //row++;
                    }

                    //Total Price of C
                    int colt = 0;
                    worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                    worksheet.Cells[row, 13].Value = "Total :";

                    foreach (var suplier in suppliers)
                    {
                        var totPrice = (double)levelC.GroupingSupplierC_Prices.Where(x => x.SupplierName == suplier).FirstOrDefault().TotalPrice;
                        worksheet.Cells[row, 14 + colt].Style.Numberformat.Format = "#,##0.0";
                        worksheet.Cells[row, 14 + colt].Value = totPrice;
                        colt = colt + 6;
                    }
                }


                //Grand Price of Supplier
                if (levels.Count > 0)
                {
                    row++;
                    int colt = 0;
                    worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                    worksheet.Cells[row, 13].Value = "Grand Total :";

                    foreach (var suplier in suppliers)
                    {
                        double totPrice = 0;

                        foreach (var levelC in levels)
                        {
                            totPrice += (double)levelC.GroupingSupplierC_Prices.Where(x => x.SupplierName == suplier).FirstOrDefault().TotalPrice;
                        }
                        worksheet.Cells[row, 14 + colt].Style.Numberformat.Format = "#,##0.0";
                        worksheet.Cells[row, 14 + colt].Value = totPrice;
                        colt = colt + 6;
                    }

                }


                //Commercial Conditions
                row++;
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x => new { x.CondDesc,x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond = p.AccCond
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 3;
                        }
                        row++;
                    }
                }


                //Technical Conditions
                row++;
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc,x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 3;
                        }
                        row++;
                    }
                }

                xlPackage.Save();
                stream.Position = 0;

                string suplierName =  suppliers.FirstOrDefault().Trim();
                string excelName = $" {ProjectName}-{suplierName}-{PackageName}-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                if (File.Exists(excelName))
                    File.Delete(excelName);

                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");

                xlPackage.SaveAs(excelName);

                return excelName;
            }
        }

        public string GenerateSupplierContract_Excel(int packageId, int supId, SearchInput input, List<TmpComparisonConditionsReply> comcondRepLst, List<TmpComparisonConditionsReply> techcondRepLst, string CostConn, string C)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            List<C> levels = GetComparisonSheet(packageId, input, supId, CostConn,C);

            var package = _mdbContext.TblPackages.Where(x => x.PkgeId == packageId).FirstOrDefault();
            string PackageName = package.PkgeName;

            var p = _context.TblParameters.FirstOrDefault();
            //var proj = _pdbContext.Tblprojects.Where(x => x.Seq == p.TsProjId).FirstOrDefault();
            //string ProjectName = proj.PrjName;
            string ProjectName = p.Project;

            List<string> suppliers = new List<string>();

            var stream = new MemoryStream();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var xlPackage = new ExcelPackage(stream))
            {
                var worksheet = xlPackage.Workbook.Worksheets.Add("BOQ Comparison");
                worksheet.Columns.AutoFit();
                worksheet.Protection.IsProtected = true;

                int row=0, j, c;

                worksheet.Cells["A1:C1"].Merge = true;
                worksheet.Cells["A2:C2"].Merge = true;
                worksheet.Cells["A3:C3"].Merge = true;
                worksheet.Cells["A4:C4"].Merge = true;
                worksheet.Cells["A5:C5"].Merge = true;

                worksheet.Cells[2, 1].Value = "Offer Summary";
                worksheet.Cells[2, 1].Style.Font.Bold = true;
                worksheet.Cells[2, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[3, 1].Value = "Project:" + ProjectName;
                worksheet.Cells[3, 1].Style.Font.Bold = true;
                worksheet.Cells[3, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[4, 1].Value = "Department :";
                worksheet.Cells[4, 1].Style.Font.Bold = true;
                worksheet.Cells[4, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Cells[5, 1].Value = PackageName;
                worksheet.Cells[5, 1].Style.Font.Bold = true;
                worksheet.Cells[5, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.SelectedRange[5, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[5, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.SelectedRange[7, 50].Style.Font.Bold = true;
                worksheet.SelectedRange[7, 50].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                worksheet.Cells["E6:F6"].Merge = true;
                worksheet.Cells[6, 5].Value = "ACC budget";
                worksheet.Cells[6, 5].Style.Font.Bold = true;
                worksheet.Cells[6, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                worksheet.Column(5).Width = 20;

                foreach (var levelC in levels)
                {
                    foreach (var g in levelC.GroupingLevels)
                    {
                        if (g.GroupingResources.Count > 0)
                        {
                            GroupingResourceModel item1 = g.GroupingResources.First();
                            //GroupingResourceModel sup = item1.GroupingResources.First();
                            string boq = item1.ResourceSeq;

                            var SupList = item1.GroupingPackageSuppliersPrices.OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).ToList();

                            int col = 7;
                            int m = 7;
                            foreach (var l in SupList)
                            {
                                worksheet.Cells[6, m].Value = l.SupplierName == "Ideal" ? l.SupplierName : l.SupplierName + " " + DateTime.Parse(l.LastRevisionDate.ToString()).ToString("dd/MM/yyyy");
                                worksheet.Cells[6, m].Style.Font.Bold = true;
                                worksheet.Columns[m].Style.WrapText = true;
                                //worksheet.Column(m).AutoFit();
                                worksheet.Cells[6, m].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                                worksheet.Cells[6, m, 6, m + 5].Merge = true;
                                m = m + 6;
                                if (!suppliers.Contains(l.SupplierName))
                                    suppliers.Add(l.SupplierName.ToString());

                                col++;
                            }
                        }

                        row = 7;
                        worksheet.Cells[row, 1].Value = "No";
                        worksheet.Cells[row, 2].Value = "Description";
                        worksheet.Column(2).Width = 70;
                        worksheet.Columns[2].Style.WrapText = true;
                        //worksheet.Column(2).AutoFit();
                        worksheet.Cells[row, 3].Value = "Unit";
                        worksheet.Cells[row, 4].Value = "Qty Total";
                        worksheet.Cells[row, 5].Value = "Unit Price";
                        worksheet.Cells[row, 6].Value = "Total Price";
                        worksheet.Column(6).Width = 15;
                        worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                        worksheet.Cells[row, 1].EntireRow.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                        row = 9;
                        j = 0;
                        //foreach (var item in level.Items)
                        //{
                        //    worksheet.Cells[row, 1].Value = j++;
                        //    worksheet.Column(2).Width = 70;
                        //    worksheet.Cells[row, 1].Value = (item.ItemO) == null ? "" : item.ItemO;
                        //    worksheet.Cells[row, 2].Value = (item.DescriptionO) == null ? "" : item.DescriptionO;
                        //    worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                        //    worksheet.Columns[2].Style.WrapText = true;

                        //    row++;

                        foreach (var res in g.GroupingResources)
                        {
                            worksheet.Cells[row, 2].Value = (res.ResourceDescription) == null ? "" : res.ResourceDescription;
                            worksheet.Cells[row, 3].Value = (res.Unit) == null ? "" : res.Unit;
                            worksheet.Cells[row, 4].Value = (res.Qty) == null ? "" : res.Qty;
                            worksheet.Cells[row, 4].Style.Numberformat.Format = "#,##0.0";
                            worksheet.Cells[row, 5].Value = (res.UnitPrice) == null ? "" : res.UnitPrice;
                            worksheet.Cells[row, 5].Style.Numberformat.Format = "#,##0.0";
                            worksheet.Cells[row, 6].Value = (res.TotalPrice) == null ? "" : res.TotalPrice;
                            worksheet.Cells[row, 6].Style.Numberformat.Format = "#,##0.0";

                            int col = 0;
                            foreach (var suplier in suppliers)
                            {
                                var v = worksheet.Cells[7, 7 + col].Value;
                                if (v == null)
                                {
                                    worksheet.Cells[7, 7 + col].Value = "Assigned Qty";
                                    worksheet.Cells[7, 8 + col].Value = "Supp. Qty";
                                    worksheet.Cells[7, 9 + col].Value = "Unit Price";
                                    worksheet.Cells[7, 10 + col].Value = "Disc %";
                                    worksheet.Cells[7, 11 + col].Value = "Final Unit Price";
                                    worksheet.Column(11 + col).Width = 15;
                                    worksheet.Cells[7, 12 + col].Value = "Total Price";
                                    worksheet.Column(12 + col).Width = 20;
                                }

                                var supReply = res.GroupingPackageSuppliersPrices.Where(x => x.BoqResourceId == res.ResourceSeq && x.SupplierName == suplier.ToString()).OrderByDescending(s => s.SupplierName).OrderByDescending(s => s.LastRevisionDate).FirstOrDefault();
                                if (supReply != null)
                                {
                                    worksheet.Cells[row, 7 + col].Value = (supReply.AssignedQty) == null ? "" : supReply.AssignedQty;
                                    worksheet.Cells[row, 7 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 8 + col].Value = (supReply.Qty) == null ? "" : supReply.Qty;
                                    worksheet.Cells[row, 8 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 9 + col].Value = (supReply.UnitPrice) == null ? "" : supReply.UnitPrice * supReply.ExchRateNow;
                                    worksheet.Cells[row, 9 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 10 + col].Value = supReply.Discount;
                                    worksheet.Cells[row, 11 + col].Value = (supReply.UPriceAfterDiscount) == null ? "" : supReply.UPriceAfterDiscount * supReply.ExchRateNow;
                                    worksheet.Cells[row, 11 + col].Style.Numberformat.Format = "#,##0.0";
                                    worksheet.Cells[row, 12 + col].Value = supReply.Qty * supReply.UPriceAfterDiscount * supReply.ExchRateNow;  //(supReply.TotalPrice) == null ? "" :
                                    worksheet.Cells[row, 12 + col].Style.Numberformat.Format = "#,##0.0";
                                }
                                col = col + 6;
                            }
                            row++;
                        }
                        row++;
                        //}
                        //row++;
                    }
                    //row++;
                }

                //Grand Price of Supplier
                if (levels.Count > 0)
                {
                    //row++;
                    int colt = 0;
                    worksheet.Cells[row, 1].EntireRow.Style.Font.Bold = true;
                    worksheet.Cells[row, 11].Value = "Grand Total :";

                    foreach (var suplier in suppliers)
                    {
                        double totPrice = 0;
                        foreach (var levelC in levels)
                        {
                            foreach (var g in levelC.GroupingLevels)
                            {
                                foreach (var res in g.GroupingResources)
                                {
                                    totPrice += res.GroupingPackageSuppliersPrices.Where(x => x.SupplierName == suplier).Sum(x => (double)((x.Qty ?? 0) * (x.UPriceAfterDiscount ?? 0) * (x.ExchRateNow ?? 0)));
                                }
                            }
                        }
                        worksheet.Cells[row, 12 + colt].Style.Numberformat.Format = "#,##0.0";
                        worksheet.Cells[row, 12 + colt].Value = totPrice;
                        colt = colt + 6;
                    }
                }


                //Commercial Conditions
                row++;
                var comcondRep = comcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var replies = comcondRep.GroupBy(x => new { x.CondDesc,x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (replies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Commercial Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in replies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = comcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 3;
                        }
                        row++;
                    }
                }



                //Technical Conditions
                row++;
                var techcondRep = techcondRepLst.OrderBy(r => r.CondDesc).ToList();

                var treplies = techcondRep.GroupBy(x => new { x.CondDesc, x.AccCond })
                .Select(p => p.FirstOrDefault())
                .Select(p => new TmpComparisonConditionsReply
                {
                    CondId = p.CondId,
                    CondDesc = p.CondDesc,
                    AccCond=p.AccCond
                })
                .ToList();

                if (treplies.Count > 0)
                {
                    worksheet.SelectedRange[row, 3].Merge = true;
                    worksheet.Cells[row, 1].Value = "Technical Conditions";
                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 1].Style.Font.Bold = true;

                    worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                    worksheet.Cells[row, 3].Value = "ACC Conditions";
                    worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;
                    worksheet.Cells[row, 3].Style.Font.Bold = true;

                    row++;
                    foreach (var reply in treplies)
                    {
                        worksheet.Cells[row, 2].Value = reply.CondDesc;
                        worksheet.Cells[row, 2].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        worksheet.Cells[row, 3, row, 3 + 4].Merge = true;
                        worksheet.Cells[row, 3].Value = reply.AccCond;
                        worksheet.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Left;

                        int colsup = 7;
                        foreach (var sup in suppliers)
                        {
                            var supReply = techcondRepLst.Where(x => x.SupName == sup.ToString() && x.CondId == reply.CondId).FirstOrDefault();
                            if (supReply != null)
                                worksheet.Cells[row, colsup].Value = (supReply.CondReply) == null ? "" : supReply.CondReply;

                            colsup = colsup + 3;
                        }
                        row++;
                    }
                }

                xlPackage.Save();
                stream.Position = 0;

                string suplierName = suppliers.FirstOrDefault();
                string excelName = $" {ProjectName}-{suplierName}-{PackageName}-{DateTime.Now.ToString("dd-MM-yyyy")}.xlsx";

                if (File.Exists(excelName))
                    File.Delete(excelName);

                excelName = excelName.Replace("/", "-");
                excelName = excelName.Replace("&", "-");

                xlPackage.SaveAs(excelName);

                return excelName;
            }
        }

        private double GetExchange(string foreignCurrency, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var curList = (from b in _mdbContext.TblCurrencies
                           select b).ToList();

            var result = from a in curList 
                         join b in _context.TblParameters
                         on a.CurId equals b.EstimatedCur
                         select new ProjectCurrency
                         {
                             curId = (int)b.EstimatedCur,
                             curCode = a.CurCode
                         };


            string localCurrency = result.FirstOrDefault().curCode;

            CurrencyConverterRepository currencyConverterRepository = new CurrencyConverterRepository();
            return currencyConverterRepository.GetCurrencyExchange(localCurrency, foreignCurrency);
        }

        public List<AcceptComment> GetRevisionAcceptance(int revId, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var acceptanceComments = _context.AcceptanceComments.Where(x=>x.Enabled == true).ToList();
            var revAcceptanceComments = _context.RevisionAcceptanceComments.Where(x => x.RevisionId == revId).ToList();
            //var result = (from  a in _dbContext.AcceptanceComments
            //join b in _dbContext.RevisionAcceptanceComments on a.Id equals b.AcceptanceCommentId into gr
            //from subpet in gr.DefaultIfEmpty()

            //select new AcceptComment
            //{
            //  acRevId = revId,
            //  acId =  a.Id,         
            //  acCaption=a.Caption,
            //  acChecked= (subpet.AcceptanceCommentId == null ) ? false : true
            //}).ToList();

            var result = acceptanceComments.Select(x => new AcceptComment { 
                acCaption = x.Caption,
                acId = x.Id,
                acRevId = revId,
                acChecked = revAcceptanceComments.FirstOrDefault(y=>y.AcceptanceCommentId == x.Id) != null? true : false,
            }).ToList();

            return result;
        }

        public bool ExcludBoq(int packId, string Item, bool isNewItem,bool exclud, string CostConn) {

            AccDbContext _context = new AccDbContext(CostConn);

            // New items are identified by NewItemId (the grid shows it as the BOQ ref);
            // parse it up-front so a normal BOQ code like "15Q00949193" never reaches int.Parse.
            int newItemId = 0;
            if (isNewItem && !int.TryParse(Item, out newItemId))
                return false;

            // A BOQ item has one tblRevisionDetails row per resource (key = revision + resource + item),
            // so every matching row of the current revisions (PrRevNo == 0) must be flagged.
            // (The previous SingleOrDefault(revision, item) threw for items with several resources.)
            var rows = (from a in _context.TblSupplierPackages
                        join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                        join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                        where a.SpPackageId == packId && b.PrRevNo == 0
                        select c);

            rows = isNewItem
                ? rows.Where(c => c.NewItemId == newItemId)
                : rows.Where(c => c.RdBoqItem == Item);

            foreach (var row in rows.ToList())
                row.IsExcluded = exclud;

            _context.SaveChanges();
            return true;
        }

        public bool ExcludRessource(int packId, string boqResSeq, bool isNewItem, bool isAlternative, bool exclud, string CostConn)
        {
            AccDbContext _context = new AccDbContext(CostConn);

            var revisionDetails = (from a in _context.TblSupplierPackages
                                   join b in _context.TblSupplierPackageRevisions on a.SpPackSuppId equals b.PrPackSuppId
                                   join c in _context.TblRevisionDetails on b.PrRevId equals c.RdRevisionId
                                   where (a.SpPackageId == packId && b.PrRevNo == 0 && 
                                   ((isNewItem == true && c.NewItemResourceId.ToString() == boqResSeq && c.IsNew == isNewItem) || (isAlternative == true && c.ParentResourceId.ToString() == boqResSeq && c.IsAlternative == isAlternative)
                                   || (isNewItem == false && isAlternative==false && c.RdResourceSeq == boqResSeq) ))
                                   select new GroupingPackageSupplierPriceModel
                                   {
                                       BoqItemO = c.RdBoqItem,
                                       BoqResourceId = c.RdResourceSeq,
                                       RevisionId = c.RdRevisionId,
                                       IsAlternative = c.IsAlternative,
                                       IsNewItem = c.IsNew,
                                       NewItemId = c.NewItemId,
                                       NewItemResourceId = c.NewItemResourceId,
                                       ParentItemO = c.ParentItemO,
                                       ParentResourceId = c.ParentResourceId

                                   }).ToList();

            foreach (var rev in revisionDetails)
            {
                var result = _context.TblRevisionDetails.SingleOrDefault(c => c.RdRevisionId == rev.RevisionId &&
                ((isNewItem == true && c.NewItemResourceId.ToString() == boqResSeq && c.IsNew == isNewItem) || (isAlternative == true && c.ParentResourceId.ToString() == boqResSeq && c.IsAlternative == isAlternative)
                || (isNewItem == false && isAlternative == false && c.RdResourceSeq == boqResSeq && c.RdBoqItem == rev.BoqItemO)));
                
                if (result != null)
                {
                    result.IsExcluded = exclud;
                }
            }
            _context.SaveChanges();
            return true;
        }
    }
}
