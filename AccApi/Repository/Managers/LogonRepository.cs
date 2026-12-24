using AccApi.Repository.Interfaces;
using AccApi.Repository.Models.MasterModels;
using AccApi.Repository.View_Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;


namespace AccApi.Repository.Managers
{
    public class LogonRepository : IlogonRepository 
    {
        private readonly MasterDbContext _mdbcontext;
        private readonly PolicyDbContext _pdbcontext;
        private readonly AccDbContext _dbcontext;
        private GlobalLists _globalLists;
        private readonly VendanCountries _vendanCountries;
        public IConfiguration Configuration { get; }

        private static PolicyDbContext pdb;
        private static PolicyDbContext _tsdbcontext;
        //private static AccDbContext costDB;

        public LogonRepository (MasterDbContext mdbcontext, PolicyDbContext pdbcontext, AccDbContext dbcontext,IConfiguration configuration, GlobalLists globalLists, VendanCountries vendanCountries)
        {
            _mdbcontext = mdbcontext;
            _globalLists = globalLists;
            _vendanCountries = vendanCountries;
            _pdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());     
            _dbcontext = new AccDbContext(_globalLists.GetAccDbconnectionString());
            Configuration = configuration;
        }

        public List<ProjectCountries> GetProjectCountries()
        {
            var countries = _mdbcontext.TblDataBases
                .Where(b => b.DbActive == 1 && b.DbLocation != "")
                .OrderBy(b => b.DbLocation)
                .Select(b => new { b.DbSeq, b.DbLocation, b.DbConnection }).ToList();

            // show only the countries where Vendan is applied
            var applied = _vendanCountries.GetApplied(countries.Select(c => ((int)c.DbSeq, c.DbConnection)));

            // this goes to the browser before login: never add server, user or password here
            return countries.Where(c => applied.Contains((int)c.DbSeq))
                .Select(c => new ProjectCountries { dbSeq = c.DbSeq, dbLocation = c.DbLocation }).ToList();
        }

        public List<Project> GetProjects(int dbSeq)
        {
            var conn = _mdbcontext.TblDataBases.Where(x => x.DbSeq == dbSeq).FirstOrDefault();
            string ConName = conn.DbConnection;
            pdb = _pdbcontext.CreateConnectionFromOut(ConName);

            string connectionString = conn.DbConnection; ;
            var TSconnection = new SqlConnectionStringBuilder(connectionString);
            string TsConName = TSconnection.ConnectionString.ToString();

            _globalLists.SetTimeSheetDbConnectionString(TsConName);

            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());

            var result = (from b in _tsdbcontext.Tblprojects
                         where ((b.PrjCostDatabase != "") && (b.PrjCostDatabase != null)) && (b.PrjVendan=="1")
                         select new Project
                         {
                             Seq = b.Seq,
                             PrjCostDatabase = b.PrjName,
                             projectName=b.PrjName
                         });
            return result.OrderBy(x=> x.projectName).ToList();
        }

        public ProjectCurrency GetProjectCurrency(int projSeq)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var result = _tsdbcontext.Tblprojects.Where(x => x.Seq == projSeq).FirstOrDefault();
            string costDb = (result.PrjCostDatabase == null) ? "" : result.PrjCostDatabase;

            if ((costDb != "") && (costDb != null))
            {
                string connectionString = Configuration.GetConnectionString("DefaultConnection");
                costDb = costDb + "_CostData";
                var connection = new SqlConnectionStringBuilder(connectionString);
                connection.InitialCatalog = costDb;

                string conName = connection.ConnectionString.ToString();
                //costDB = _dbcontext.CreateConnectionFromOut(conName);

                _globalLists.SetAccDbConnectionString(conName);

                AccDbContext _context = new AccDbContext(_globalLists.GetAccDbconnectionString());

                var curList = (from b in _mdbcontext.TblCurrencies
                               select b).ToList();

                int EstimCurrID =(int)_context.TblParameters.FirstOrDefault().EstimatedCur;

                var cur = curList.Where(x => x.CurId == EstimCurrID).FirstOrDefault();

                ProjectCurrency projCur = new ProjectCurrency();
                projCur.curId = cur.CurId;
                projCur.curCode = cur.CurCode;  
                    
                return projCur;
            }
            else
                return null;
        }

        //fouad
        public LoginResponse GetLogin(string username, string pass, int projSeq)
        {
            //usr = checkCredentials(user, pass);
            LoginResponse resp =new LoginResponse();

            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var result = _tsdbcontext.TblUsers.Where(x => x.UsrId == username && x.UsrPwd == pass).FirstOrDefault();

            User usr = new User();
            if (result != null) {
                usr.UsrId = result.UsrId;
                usr.UsrDesc = result.UsrDesc;
                usr.UsrAdmin = result.UsrAdmin;
                usr.UsrEmail = result.UsrEmail;
                usr.UsrEmailSignature = result.EmailSignature;
            }
            else
            {
                resp.Success = false;
                resp.User = null;
                resp.Message = "Invalid Credential";

                return resp;
            }

            string trimmedEmail = result.UsrEmail?.Trim() ?? "";
            bool isValidEmail = !string.IsNullOrWhiteSpace(trimmedEmail) &&
                                System.Text.RegularExpressions.Regex.IsMatch(trimmedEmail,
                                    @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            if (!isValidEmail)
            {
                resp.Success = false;
                resp.User = null;
                resp.Message = "Your email address is missing or invalid. Please contact your system administrator in the IT Development section.";
                return resp;
            }

            bool isAdmin = (bool)(usr.UsrAdmin==null ? false : usr.UsrAdmin);
            if (!isAdmin)
            {
                var accAllProjects = _tsdbcontext.TblPermissions.Where(x => x.PrmGrpUsrId == username && x.PrmFuncId == "AccessAllProjects" && x.PrmRead == 1).FirstOrDefault();
                if (accAllProjects == null)
                {
                    var query = _tsdbcontext.TblUsersProjects.Where(x => x.UpUserId == username && x.UpProject == projSeq).FirstOrDefault();
                    if (query == null)
                    {
                        resp.Success = false;
                        resp.User = null;
                        resp.Message = "You have no permission to access this Project.";

                        return resp;
                    }
                }
                //if (!checkAccessProject(username, projSeq))
                //{
                //    usr = null;
                //    return usr;
                //}
            }

            string connString = connectToProject(projSeq);

            if (connString=="")
            { 
                resp.Success = false;
                resp.User = null;
                resp.Message = "Connection error";

                return resp;
            }

            // Vendan must be activated from Estimation for this project
            // (select 1 from tblParameters where isnull(readyVenDan,0) = 0)
            using (var costContext = new AccDbContext(connString))
            {
                bool notReady = costContext.TblParameters.Any(x => (x.ReadyVenDan ?? 0) == 0);
                if (notReady)
                {
                    resp.Success = false;
                    resp.User = null;
                    resp.VendanNotReady = true;
                    resp.Message = "Vendan is not ready for this project, please activate from Estimation.";

                    return resp;
                }
            }

            if (usr != null)
            {
                var prj = _tsdbcontext.Tblprojects.Where(x => x.Seq == projSeq).FirstOrDefault();
                if(prj != null)
                {
                  usr.UsrLoggedProjectName = prj.PrjName;
                  usr.usrLoggedConnString = connString;
                  usr.usrLoggedCostDB = prj.PrjCostDatabase;
                  usr.usrLoggedTSConnString = _globalLists.GetTimeSheetDbconnectionString();
                }

                resp.Success = true;
                resp.User = usr;
                resp.Message = "";
            }

            return resp;
        }

        private string  connectToProject(int projSeq)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var result = _tsdbcontext.Tblprojects.Where(x => x.Seq == projSeq).FirstOrDefault();
            string costDb = (result.PrjCostDatabase == null) ? "" : result.PrjCostDatabase ;

            if ((costDb != "") && (costDb != null))
            {
                string connectionString = Configuration.GetConnectionString("DefaultConnection");
                costDb = costDb + "_CostData";
                var connection = new SqlConnectionStringBuilder(connectionString);
                connection.InitialCatalog = costDb;
              
                string conName = connection.ConnectionString.ToString();
                var db = _dbcontext.CreateConnectionFromOut(conName);

                _globalLists.SetAccDbConnectionString(conName);

                return conName;
            }
            else
                return "";
        }

        public bool ConnectToDB(string connString)
        {
            //var connection = new SqlConnectionStringBuilder(connString);

            //string conName = connection.ConnectionString.ToString();
            //var db = _dbcontext.CreateConnectionFromOut(conName);

            _globalLists.SetAccDbConnectionString(connString);
            return true;
        }

        private static void ChangeSqlDatabase(string connectionString)
        {
            // Assumes connectionString represents a valid connection string
            // to the AdventureWorks sample database.
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.ChangeDatabase("Northwind");
                Console.WriteLine("Database: {0}", connection.Database);
            }
        }

        private User checkCredentials(string username, string password)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());

            var result = from u in _tsdbcontext.TblUsers                
                        where u.UsrId == username &&
                        u.UsrPwd == password
                        select new User
                        {UsrId=u.UsrId,
                            UsrDesc=u.UsrDesc,
                            UsrAdmin=u.UsrAdmin,
                            UsrEmail=u.UsrEmail,
                            UsrEmailSignature=u.EmailSignature
                        };
            User user = new User();
            user = result.FirstOrDefault();
   
            return user;
        }

        public User GetUser(string username)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var result = from u in _tsdbcontext.TblUsers
                         where u.UsrId == username
                         select new User
                         {
                             UsrId = (u.UsrId == null) ? "" : u.UsrId,
                             UsrDesc = (u.UsrDesc == null) ? "" : u.UsrDesc,
                             UsrAdmin = (u.UsrAdmin == null) ? false : u.UsrAdmin,
                             UsrEmail = (u.UsrEmail == null) ? "" : u.UsrEmail,
                             UsrEmailSignature = (u.EmailSignature == null) ? "" : u.EmailSignature
                         };

            return result.FirstOrDefault();
        }

        private bool checkAccessProject(string username, int projSeq)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());

            var query = from p in _tsdbcontext.Tblprojects
                        join u in _tsdbcontext.TblUsersProjects 
                        on p.Seq equals u.UpProject
                        where u.UpUserId == username &&
                         p.Seq== projSeq
                        select u;

            return query.FirstOrDefault() != null;
        }

        public List<EmailTemplate> GetSuppliersEmailTemplate(string Lang,int packId  ,string projName,string revExpiryDate, string userName = "")
        {
            var pack = _mdbcontext.TblPackages.Where(x => x.PkgeId == packId).FirstOrDefault();

            string PackageName = "";
            if (pack!=null)
                 PackageName = pack.PkgeName;

            var result = (from b in _mdbcontext.TblEmailTemplates
                         where (Lang == null || b.EtLang == Lang)
                         select new EmailTemplate
                         {
                             EtSeq=b.EtSeq,
                             EtContent=b.EtContent,
                             EtLang=b.EtLang
                         }).ToList();
            //return result.FirstOrDefault();

            string projectCountry = _pdbcontext.Tblprojects.Where(x => x.PrjName == projName).Select(p => p.PrjCountry).FirstOrDefault();

            string senderEmail = "";
            if (!string.IsNullOrWhiteSpace(userName))
            {
                var user = GetUser(userName);
                senderEmail = user?.UsrEmail ?? "";
            }

            foreach (var tmp in result)
            {
                tmp.EtContent= tmp.EtContent.Replace("packageName", PackageName);
                tmp.EtContent = tmp.EtContent.Replace("projectName", projName);
                tmp.EtContent = tmp.EtContent.Replace("projectCountry", projectCountry);

                if (revExpiryDate!="" && revExpiryDate != null)
                tmp.EtContent = tmp.EtContent.Replace("expiryDate", DateTime.Parse(revExpiryDate.ToString()).ToString("dd-MM-yyyy"));

                if (!string.IsNullOrWhiteSpace(senderEmail))
                    tmp.EtContent = tmp.EtContent.Replace("senderEmail", senderEmail);
            }

            return result;
        }

        public EmailTemplate GetDefaultProjectEmailTemplate(string costDb)
        {
            //_tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var lang = _pdbcontext.Tblprojects.Where(x => x.PrjCostDatabase == costDb).Select(p => p.PrjCostDbEmailTemplate).FirstOrDefault();
            var result = _mdbcontext.TblEmailTemplates.Where(x => x.EtLang == lang).Select(b => new EmailTemplate
            {
                EtSeq = b.EtSeq,
                EtContent = b.EtContent,
                EtLang = b.EtLang
            });

            return result.FirstOrDefault();
        }


        public bool SaveEmailTemplate(int id, string emailbody)
        {
            var result = _mdbcontext.TblEmailTemplates.Where(x => x.EtSeq == id).FirstOrDefault();
            result.EtContent = emailbody;

            if (result != null)
            {
                _mdbcontext.TblEmailTemplates.Update(result);
                _mdbcontext.SaveChanges();
                return true;
            }
            else
                return false;
        }

        public List<TopManagement> GetManagementEmail(string filter)
        {
            var result = (from b in _mdbcontext.TblManagementUsers
                         select new TopManagement
                         {
                             Id = b.Seq,
                             UserName=b.UserName,
                             Mail = b.Mail,
                             Occupation = b.Occupation
                         }).ToList();

            if (filter != null)
            {
                result = result.Where(x => string.Concat(x.UserName.ToUpper(), x.Mail.ToUpper(), x.Occupation.ToUpper()).Contains(filter.ToUpper())).ToList();
            }
            return result.ToList();
        }

        public bool AddManagementEmail(List<TopManagement> users)
        {
            foreach(var item in users)
            { 
               var result = new TblManagementUser {  Mail = item.Mail, UserName = item.UserName, Occupation = item.Occupation};
              _mdbcontext.Add<TblManagementUser>(result);
              _mdbcontext.SaveChanges();
            }
            
            return true;
        }

        public bool UpdateManagementEmail(TopManagement user)
        {
            var result = _mdbcontext.TblManagementUsers.Where(x => x.Seq == user.Id).FirstOrDefault();
            result.Mail = user.Mail;
            result.Occupation = user.Occupation;
            result.UserName = user.UserName;

            if (result != null)
            {
                _mdbcontext.TblManagementUsers.Update(result);
                _mdbcontext.SaveChanges();
                return true;
            }
            else
                return false;
        }

        public bool DeleteManagementEmail(int id)
        {
            var result = _mdbcontext.TblManagementUsers.Where(x => x.Seq == id).FirstOrDefault();

            if (result != null)
            {
                _mdbcontext.TblManagementUsers.Remove(result);
                _mdbcontext.SaveChanges();
                return true;
            }
            else
                return false;
        }

       public bool hasPermission(string user, string functionId)
        {
            _tsdbcontext = new PolicyDbContext(_globalLists.GetTimeSheetDbconnectionString());
            var result = _tsdbcontext.TblPermissions.Where(x => x.PrmGrpUsrId == user && x.PrmFuncId==functionId && x.PrmRead==1).FirstOrDefault();
            if (result != null)
            {
                return true;
            }
            else
                return false;
        }


    }
}
