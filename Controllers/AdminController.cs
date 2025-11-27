using FaceApp2.services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FaceApp2.Controllers
{
    public class AdminController : Controller
    {
        private readonly AccountService _accountService;

        private readonly CultureService _cultureService;

        private readonly SendCodeOnMale _sendCodeOnMale;

        private readonly ILogger<AccountController> _logger;

        public AdminController(AccountService accountService, ILogger<AccountController> logger, CultureService cultureService, SendCodeOnMale sendCodeOnMale)
        {
            this._cultureService = cultureService;
            this._accountService = accountService;
            this._logger = logger;
            this._sendCodeOnMale = sendCodeOnMale;
        }
        // GET: AdminController
        public async Task<IActionResult> OnAdminControlPanel()
        {
            return View("~/Views/Profiles/AdminControlPanel.cshtml");
        }




        // GET: AdminController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: AdminController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: AdminController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: AdminController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: AdminController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: AdminController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: AdminController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
