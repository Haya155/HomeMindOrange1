
using HomeMindOrange1.Models;
using HomeMindOrange1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using HomeMindOrange1.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace HomeMindOrange1.Areas.Individual.Controllers
{
    [Area("Individual")]
    [Authorize(Roles = "Individual")]
    public class PaymentReceiptController : Controller
    {
        [HttpGet("payment-receipt")]
        public IActionResult PaymentReceipt() => View();
    }
}
