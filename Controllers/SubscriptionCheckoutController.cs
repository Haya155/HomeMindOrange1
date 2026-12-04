using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using HomeMindOrange1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
namespace HomeMindOrange1.Controllers;
[Authorize(Roles="Individual,CompanyAdmin,Technician,ServiceCenter")]
[Route("subscription-checkout")]
[AutoValidateAntiforgeryToken]
public class SubscriptionCheckoutController(ApplicationDbContext db, UserManager<ApplicationUser> users, JoPaccPaymentService gateway, IWebHostEnvironment env) : Controller {
 [HttpGet("")]
 public async Task<IActionResult> Index() {
  if (!env.IsDevelopment()) return NotFound();
  var uid=users.GetUserId(User)!;
  ViewBag.Key=Guid.NewGuid();
  return View(await db.SubscriptionTransactions.AsNoTracking().Where(x=>x.UserId==uid).OrderByDescending(x=>x.CreatedAt).Take(20).ToListAsync());
 }
 [HttpPost("start")]
 public async Task<IActionResult> Start(Guid key, string kind) {
  if (!env.IsDevelopment()) return NotFound();
  if (key==Guid.Empty || kind!="AI") return BadRequest();
  var uid=users.GetUserId(User)!;
  SubscriptionTransaction row;
  await using(var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable)) {
   var existing=await db.SubscriptionTransactions.FindAsync(key);
   if(existing!=null) {
    if(existing.UserId!=uid) return Forbid();
    if(existing.Kind!=kind) return Conflict();
    return RedirectToAction(nameof(Index));
   }
   var plan=await db.AIPlans.SingleAsync(x=>x.IsPremium);
   if(plan.MonthlyPrice<=0) return BadRequest();
   var now=DateTime.UtcNow;
   var recent=await db.SubscriptionTransactions.CountAsync(x=>x.UserId==uid && x.CreatedAt>=now.AddSeconds(-30));
   row=new SubscriptionTransaction {Id=key,UserId=uid,Kind=kind,TargetId=plan.AIPlanId,Amount=plan.MonthlyPrice,CreatedAt=now,SecurityAlert=recent>=2};
   db.SubscriptionTransactions.Add(row);
   await db.SaveChangesAsync(); await tx.CommitAsync();
  }
  var amount=new {amount=row.Amount,currency="JOD"};
  var payload=new {groupHeader=new {batchBooking="true",numberOfTrx="1",paymentMethod="DOMESTIC.CLIQ",totalTrxAmount=amount,batchPurpose="PIS.IPS.Initiation.ecom"},instructionsInfo=new[]{new {trxAmount=amount,identifications=new {endToEnd="HM-"+key.ToString("N")},remittanceInformation=new {unstructured=new[]{"HOMEmind sandbox subscription"}}}}};
  try {
   using var response=await gateway.InitiatePaymentAsync(payload,key);
   if(response.RootElement.TryGetProperty("messageId",out var id)) row.MessageId=id.GetString();
   row.State="AwaitingVerification";
  } catch(Exception) { row.State="Unknown"; }
  await db.SaveChangesAsync();
  return RedirectToAction(nameof(Index));
 }
 [HttpPost("status")]
 public async Task<IActionResult> Status(Guid key) {
  if(!env.IsDevelopment()) return NotFound();
  var row=await db.SubscriptionTransactions.FindAsync(key);
  if(row==null) return NotFound();
  if(row.UserId!=users.GetUserId(User)) return Forbid();
  if(string.IsNullOrWhiteSpace(row.MessageId)) return Conflict("Payment reference unavailable; manual reconciliation required.");
  try { using var result=await gateway.GetPaymentStatusAsync(row.MessageId); TempData["PaymentNotice"]="Sandbox status retrieved. Settlement is not verified; subscription unchanged."; }
  catch(Exception) { TempData["PaymentNotice"]="Status unavailable. Do not submit a new payment."; }
  return RedirectToAction(nameof(Index));
 }
}
