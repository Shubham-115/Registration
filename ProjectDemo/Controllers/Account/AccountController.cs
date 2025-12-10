using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using Newtonsoft.Json.Converters;
using ProjectDemo.DataAccess;
using ProjectDemo.DataSecurity;
using ProjectDemo.Models;
using ProjectDemo.Models.Account;
using System.Text;

namespace ProjectDemo.Controllers.Accounts
{
    public class AccountController : Controller
    {
        private readonly DataAccessLayer dal;
        private readonly SecureData secure;

        public AccountController()
        {
            dal = new DataAccessLayer();
            secure = new SecureData();
        }


        public IActionResult Index()
        {
            return View();
        }



        // Get singUp Action Method
        public IActionResult SignUp()
        {
            return View();
        }


        // SignUp post Action method
        [HttpPost]
        public IActionResult SignUp(UserSignUp signUp)
        {          

            if (ModelState.IsValid)
            {
              // signUp.EmailID = secure.Encrypt(signUp.EmailID);
              // signUp.MobileNo = secure.Encrypt(signUp.MobileNo);

                if (dal.Isexist(signUp.EmailID))
                {
                    TempData["msg"] = "User Already Exist ! Please Login ";
                    return RedirectToAction("Login");
                }
                // crate session to Verify and insert the date through the verify Action method 
                HttpContext.Session.SetString("EmailID", signUp.EmailID);
                HttpContext.Session.SetString("MobileNo", signUp.MobileNo);
                HttpContext.Session.SetString("FirstName", signUp.FirstName);
                HttpContext.Session.SetString("LastName", signUp.LastName);

                return RedirectToAction("Verify");
            }
            return View(signUp);
        }

        // Get Login Action method 
        public IActionResult Login()
        {
            return View();
        }

        // Post Login Action method 
        [HttpPost]
        public IActionResult Login(UserLogin login)
        {
           
            if (ModelState.IsValid)
            {

                //login.EmailID = secure.Encrypt(login.EmailID);
                string Email = login.EmailID;

                if (!dal.Isexist(login))
                {
                    TempData["NotFound"] = "User Not Registered ...  ! please Register";
                    return RedirectToAction("Login");
                }

                // convert the plain password string to HashPassword string
                string Password = dal.ConvertHashPassword(login.Password);

                if (dal.VerifyEmailPassword(login.EmailID, Password))
                {
                    HttpContext.Session.SetString("EmailID", Email);
                    dal.UpdateLoginTime(Email);

                    return RedirectToAction("Dashbord");
                }
                else
                {
                    TempData["Error"] = "Invalid Email and Password";
                    return RedirectToAction("Login");
                }
            }
            return View("login");
        }

        // store the Email OTP and Mobile OTP for store in the database
        string otpEmail;
        string otpMob;

        [HttpGet]// verify Action method where email and mobile verify by otp
        public IActionResult Verify()
        {
            otpEmail = dal.GenerateRandomString(4);
            otpMob = dal.GenerateRandomString(4);

            HttpContext.Session.SetString("otpEmail", otpEmail);
            HttpContext.Session.SetString("otpMob", otpMob);
            ViewData["otpMob"] = otpMob;
            ViewData["otpEmail"] = otpEmail;

            return View();
        }


        [HttpPost]
        public IActionResult Verify(VerifiedEmailMobile verify)
        {
            if (ModelState.IsValid)
            {

                string OTPCode = HttpContext.Session.GetString("otpEmail");
                DateTime OTPGeneratedAt = DateTime.Now;
                string savedMobOTP = HttpContext.Session.GetString("otpMob");


                string EmailID = HttpContext.Session.GetString("EmailID");
                if (dal.Isexist(EmailID))
                {
                    return RedirectToAction("Passwordchange");
                }

                if (verify.OTPEmailID == OTPCode && verify.OTPMobile == savedMobOTP)
                {
                    TempData["Verify"] = "Verification Successful";

                    //string EmailID = HttpContext.Session.GetString("EmailID");                                 

                    string MobileNo = HttpContext.Session.GetString("MobileNo");
                    string FirstName = HttpContext.Session.GetString("FirstName");
                    string LastName = HttpContext.Session.GetString("LastName");

                    string result = dal.Signup(EmailID, MobileNo, FirstName, LastName, OTPCode, OTPGeneratedAt);


                    if (result != null)
                    {
                        TempData["FirstPassword"] = " Your First login PassWord is :" + result;
                        // dal.setStatus(EmailID, 0);
                        return RedirectToAction("Login");
                    }
                }

                TempData["Verify"] = "Verification Failed....";
                return RedirectToAction("Verify");
            }

            return View("Verify");
        }

        public IActionResult Dashbord()
        {
           // string Encryptemail = HttpContext.Session.GetString("EmailID");
           // string email = secure.Decript(Encryptemail);
           string email = HttpContext.Session.GetString("EmailID");


            if (email == null)
            {
                TempData["Failed"] = " Please Enter Your Email ";
                return RedirectToAction("Login");
            }

            if (!dal.UserStatus(email))
            {

                TempData["ChangePassword"] = "Please Change your Password first";
                HttpContext.Session.SetString("EmailID", email);

                return RedirectToAction("PasswordChange");
            }
            ViewBag.EmailID = email;
            HttpContext.Session.SetString("EmailID", email);
            return View();
        }


        public IActionResult LogOut()
        {
            string email = HttpContext.Session.GetString("EmailID");
            // dal.setStatus(email, 0);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");

        }


        public IActionResult Passwordchange()
        {


            return View();

        }

        [HttpPost]
        public IActionResult Passwordchange(PasswordChange passChange)
        {
            if (ModelState.IsValid)
            {
                if (passChange.PasswordHash != passChange.ConfirmPassword)
                {
                    ViewData["MissMatch"] = " Password does not match ";
                    return View();
                }

                string EmailID = HttpContext.Session.GetString("EmailID");

                string result = dal.PassWordChange(EmailID, passChange.PasswordHash);
                TempData["SuccessChange"] = result;
                dal.setStatus(EmailID, 1);
                return RedirectToAction("Dashbord");
            }

            return View();

        }

        public IActionResult ForgotPassword()
        {
            // return RedirectToAction("Verify");
            return View();
        }
        [HttpPost]
        public IActionResult ForgotPassword(ForgotPassword fp)
        {
            if (ModelState.IsValid)
            {

               // fp.EmailID = secure.Encrypt(fp.EmailID);
               // fp.MobileNo = secure.Encrypt(fp.MobileNo);
                if (dal.IsValidEmailAndMobile(fp.EmailID, fp.MobileNo))
                {
                    HttpContext.Session.SetString("EmailID", fp.EmailID);
                    dal.setStatus(fp.EmailID, 0);
                    return RedirectToAction("Verify");
                }
                else
                {
                    TempData["NotExist"] = "Please Enter Correct Email and Mobile Number";
                    return View();
                }
                //return View();
            }
            return View();
        }


        // random action to check the encryption and decryption work properly 
        public IActionResult random()
        {
            string Encrypted = "abcd@gmal.com";
            string enc = secure.Encrypt(Encrypted);

            string dec = secure.Decript(enc);

            ViewData["dec"] = dec;
            ViewData["xyz"] = enc;
            return View();

        }


        public IActionResult CreateProfile()
        {
           
            return View();
        }

    }

}
