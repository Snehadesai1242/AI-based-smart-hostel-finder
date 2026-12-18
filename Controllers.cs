using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
public class BaseC : Controller { protected Db db; public BaseC(Db d){db=d;}
 protected int Uid=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
 protected void Favs(){ ViewBag.Favs = User.Identity.IsAuthenticated ? db.Favorites.Where(f=>f.UserId==Uid).Select(f=>f.PropertyId).ToList() : new List<int>(); }
 protected IQueryable<Property> Props()=>db.Properties.Include(p=>p.Images).Include(p=>p.Reviews); }

public class HomeController : BaseC { Ai ai; public HomeController(Db d,Ai a):base(d){ai=a;}
 public async Task<IActionResult> Index(string q,string type,decimal? max,string gender,string sort,int page=1,bool wifi=false,bool food=false,bool ac=false){
  var r=Props().Where(p=>p.Approved);
  if(!string.IsNullOrWhiteSpace(q)) r=r.Where(p=>p.Title.Contains(q)||p.Address.Contains(q)||p.Description.Contains(q));
  if(!string.IsNullOrEmpty(type)) r=r.Where(p=>p.Type==type);
  if(max.HasValue) r=r.Where(p=>p.Price<=max);
  if(!string.IsNullOrEmpty(gender)) r=r.Where(p=>p.Gender==gender||p.Gender=="Any");
  if(wifi) r=r.Where(p=>p.Wifi); if(food) r=r.Where(p=>p.Food); if(ac) r=r.Where(p=>p.Ac);
  r=sort switch{"low"=>r.OrderBy(p=>p.Price),"high"=>r.OrderByDescending(p=>p.Price),_=>r.OrderByDescending(p=>p.Id)};
  int total=await r.CountAsync(); const int sz=9; int pages=Math.Max(1,(int)Math.Ceiling(total/(double)sz)); page=Math.Clamp(page,1,pages);
  ViewBag.Page=page; ViewBag.Pages=pages; ViewBag.Total=total; Favs();
  return View(await r.Skip((page-1)*sz).Take(sz).ToListAsync()); }
 public async Task<IActionResult> Details(int id){ var p=await Props().FirstOrDefaultAsync(x=>x.Id==id); if(p==null)return NotFound();
  bool mine=User.Identity.IsAuthenticated&&(User.IsInRole("Admin")||p.OwnerId==Uid); if(!p.Approved&&!mine)return NotFound();
  ViewBag.CanReview=User.Identity.IsAuthenticated&&await db.Bookings.AnyAsync(b=>b.PropertyId==id&&b.UserId==Uid&&b.PaymentStatus=="Paid");
  Favs(); return View(p); }
 public IActionResult Map()=>View();
 public IActionResult Recommend()=>View(new RecVm());
 [HttpPost,EnableRateLimiting("ai")] public async Task<IActionResult> Recommend(RecVm v){ if(!ModelState.IsValid)return View(v);
  var ps=await Props().Where(p=>p.Approved).Take(60).ToListAsync(); var (recs,ai)=await ai.Recommend(v,ps);
  v.UsedAi=ai; v.Results=recs.Select(r=>(ps.First(p=>p.Id==r.Id),r)).ToList(); Favs(); return View(v); }
 public IActionResult Error(int? code)=>View(code); }

public class AccountController : BaseC { IPasswordHasher<User> ph; Notifier n; public AccountController(Db d,IPasswordHasher<User> ph,Notifier n):base(d){this.ph=ph;this.n=n;}
 public IActionResult Login(string returnUrl)=>View(new LoginVm{ReturnUrl=returnUrl}); public IActionResult Register()=>View(new RegisterVm());
 [HttpPost,EnableRateLimiting("auth")] public async Task<IActionResult> Login(LoginVm m){ if(!ModelState.IsValid)return View(m); var email=m.Email.Trim().ToLower(); var u=await db.Users.FirstOrDefaultAsync(x=>x.Email==email);
  if(u!=null&&u.LockedUntil>DateTime.UtcNow){ModelState.AddModelError("","Account temporarily locked after too many attempts. Try again in a few minutes.");return View(m);}
  bool ok=u!=null&&ph.VerifyHashedPassword(u,u.PasswordHash,m.Password)!=PasswordVerificationResult.Failed;
  if(!ok){ if(u!=null){u.Failed++; if(u.Failed>=5){u.LockedUntil=DateTime.UtcNow.AddMinutes(10);u.Failed=0;} await db.SaveChangesAsync();} ModelState.AddModelError("","Invalid email or password.");return View(m); }
  u.Failed=0;u.LockedUntil=null; await db.SaveChangesAsync(); await SignIn(u); return Url.IsLocalUrl(m.ReturnUrl)?Redirect(m.ReturnUrl):RedirectToAction("Index","Dashboard"); }
 [HttpPost,EnableRateLimiting("auth")] public async Task<IActionResult> Register(RegisterVm m){ if(!ModelState.IsValid)return View(m); var email=m.Email.Trim().ToLower();
  if(await db.Users.AnyAsync(x=>x.Email==email)){ModelState.AddModelError("Email","This email is already registered.");return View(m);}
  var u=new User{Name=m.Name.Trim(),Email=email,Phone=m.Phone,Role=m.Role=="Owner"?"Owner":"User"}; u.PasswordHash=ph.HashPassword(u,m.Password); db.Users.Add(u); await db.SaveChangesAsync();
  await n.Both(u,"Welcome to HostelFinder Pro",$"<h3>Welcome, {Notifier.E(u.Name)}!</h3><p>Your account is ready. Start exploring verified hostels, PGs and flats in Gadhinglaj.</p>","Welcome to HostelFinder Pro! Your account is ready.");
  await SignIn(u); return RedirectToAction("Index","Dashboard"); }
 async Task SignIn(User u){ var id=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,u.Id.ToString()),new Claim(ClaimTypes.Name,u.Name),new Claim(ClaimTypes.Role,u.Role)},CookieAuthenticationDefaults.AuthenticationScheme); await HttpContext.SignInAsync(new ClaimsPrincipal(id)); }
 [HttpPost] public async Task<IActionResult> Logout(){ await HttpContext.SignOutAsync(); return RedirectToAction("Index","Home"); } }

[Authorize] public class ActionController : BaseC { Notifier n; public ActionController(Db d,Notifier n):base(d){this.n=n;}
 IActionResult Back(){ var b=Request.Headers.Referer.ToString(); return Uri.TryCreate(b,UriKind.Absolute,out var u)&&u.Host==Request.Host.Host?LocalRedirect(u.PathAndQuery):Redirect("/"); }
 [HttpPost] public async Task<IActionResult> Fav(int id){ if(!await db.Properties.AnyAsync(p=>p.Id==id))return NotFound(); var f=await db.Favorites.FirstOrDefaultAsync(x=>x.PropertyId==id&&x.UserId==Uid); if(f==null)db.Favorites.Add(new Favorite{PropertyId=id,UserId=Uid}); else db.Favorites.Remove(f); await db.SaveChangesAsync(); return Back(); }
 [HttpPost] public async Task<IActionResult> Book(int id,DateTime from,int months){ var p=await db.Properties.FirstOrDefaultAsync(x=>x.Id==id&&x.Approved); if(p==null)return NotFound();
  if(from.Date<DateTime.Today||from.Date>DateTime.Today.AddYears(1)||months<1||months>12){TempData["Err"]="Please choose a valid start date (within one year) and 1-12 months.";return Back();}
  if(await db.Bookings.AnyAsync(b=>b.PropertyId==id&&b.UserId==Uid&&b.Status=="Pending")){TempData["Err"]="You already have a pending booking for this property.";return Back();}
  var bk=new Booking{PropertyId=id,UserId=Uid,FromDate=from.Date,Months=months,Amount=p.Price*months}; db.Bookings.Add(bk); await db.SaveChangesAsync();
  var owner=await db.Users.FindAsync(p.OwnerId); var me=await db.Users.FindAsync(Uid);
  await n.Both(owner,"New booking request",$"<p><b>{Notifier.E(me.Name)}</b> requested <b>{Notifier.E(p.Title)}</b> from {from:dd MMM yyyy} for {months} month(s).</p>",$"New booking request for {p.Title} from {me.Name}.");
  await n.Both(me,"Booking request received",$"<p>Your request for <b>{Notifier.E(p.Title)}</b> (₹{bk.Amount:N0}) was sent. Complete payment from your dashboard to confirm.</p>",$"Booking request for {p.Title} received. Pay from your dashboard to confirm.");
  TempData["Msg"]="Booking request sent. Complete payment to confirm."; return RedirectToAction("Index","Dashboard"); }
 [HttpPost] public async Task<IActionResult> Cancel(int id){ var b=await db.Bookings.FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==Uid); if(b!=null&&b.PaymentStatus=="Unpaid"&&b.Status=="Pending"){db.Bookings.Remove(b);await db.SaveChangesAsync();TempData["Msg"]="Booking cancelled.";} return RedirectToAction("Index","Dashboard"); }
 [HttpPost] public async Task<IActionResult> Enquire(int id,string message){ var p=await db.Properties.FindAsync(id); message=(message??"").Trim(); if(p==null)return NotFound();
  if(message.Length<5||message.Length>500){TempData["Err"]="Message must be 5-500 characters.";return Back();}
  db.Enquiries.Add(new Enquiry{PropertyId=id,UserId=Uid,Name=User.Identity.Name,Message=message}); await db.SaveChangesAsync();
  await n.Both(await db.Users.FindAsync(p.OwnerId),"New enquiry",$"<p><b>{Notifier.E(User.Identity.Name)}</b> asked about <b>{Notifier.E(p.Title)}</b>:</p><blockquote>{Notifier.E(message)}</blockquote>",$"New enquiry for {p.Title} from {User.Identity.Name}.");
  TempData["Msg"]="Enquiry sent to the owner."; return Back(); }
 [HttpPost] public async Task<IActionResult> Review(int id,int rating,string comment){ comment=(comment??"").Trim();
  if(rating<1||rating>5||comment.Length>500){TempData["Err"]="Invalid review.";return Back();}
  if(!await db.Bookings.AnyAsync(b=>b.PropertyId==id&&b.UserId==Uid&&b.PaymentStatus=="Paid")){TempData["Err"]="Only guests with a paid booking can review.";return Back();}
  var r=await db.Reviews.FirstOrDefaultAsync(x=>x.PropertyId==id&&x.UserId==Uid); if(r==null)db.Reviews.Add(r=new Review{PropertyId=id,UserId=Uid}); r.UserName=User.Identity.Name;r.Rating=rating;r.Comment=comment;r.Created=DateTime.UtcNow;
  await db.SaveChangesAsync(); TempData["Msg"]="Thanks for your review!"; return Back(); }
 [Authorize(Roles="Owner,Admin")][HttpPost] public async Task<IActionResult> Status(int id,string status){ if(status!="Pending"&&status!="Confirmed"&&status!="Rejected")return BadRequest();
  var b=await db.Bookings.Include(x=>x.Property).Include(x=>x.User).FirstOrDefaultAsync(x=>x.Id==id); if(b==null)return NotFound();
  if(User.IsInRole("Admin")||b.Property.OwnerId==Uid){ b.Status=status; await db.SaveChangesAsync(); await n.Both(b.User,$"Booking {status}",$"<p>Your booking for <b>{Notifier.E(b.Property.Title)}</b> is now <b>{status}</b>.</p>",$"Your booking for {b.Property.Title} is {status}."); }
  return RedirectToAction("Index","Dashboard"); }
 [Authorize(Roles="Admin")][HttpPost] public async Task<IActionResult> DeleteUser(int id){ var u=await db.Users.FindAsync(id); if(u==null||u.Role=="Admin")return RedirectToAction("Index","Dashboard");
  if(await db.Properties.AnyAsync(p=>p.OwnerId==id)){TempData["Err"]="Delete this owner's properties first.";return RedirectToAction("Index","Dashboard");}
  db.Favorites.RemoveRange(db.Favorites.Where(f=>f.UserId==id)); db.Enquiries.RemoveRange(db.Enquiries.Where(e=>e.UserId==id)); db.Reviews.RemoveRange(db.Reviews.Where(r=>r.UserId==id)); db.Users.Remove(u); await db.SaveChangesAsync(); return RedirectToAction("Index","Dashboard"); } }

[Authorize] public class DashboardController : BaseC { public DashboardController(Db d):base(d){}
 public async Task<IActionResult> Index(){ var role=User.FindFirstValue(ClaimTypes.Role); ViewBag.Role=role;
  var bk=db.Bookings.Include(b=>b.Property).Include(b=>b.User).AsQueryable(); var pr=Props(); var en=db.Enquiries.Include(e=>e.Property).AsQueryable(); ViewBag.FavList=new List<Property>();
  if(role=="User"){ bk=bk.Where(b=>b.UserId==Uid); en=en.Where(e=>e.UserId==Uid); var ids=await db.Favorites.Where(f=>f.UserId==Uid).Select(f=>f.PropertyId).ToListAsync(); ViewBag.FavList=await Props().Where(p=>ids.Contains(p.Id)).ToListAsync(); }
  if(role=="Owner"){ bk=bk.Where(b=>b.Property.OwnerId==Uid); pr=pr.Where(p=>p.OwnerId==Uid); en=en.Where(e=>e.Property.OwnerId==Uid); }
  ViewBag.Users=role=="Admin"?await db.Users.OrderBy(u=>u.Id).ToListAsync():new List<User>();
  ViewBag.Props=role=="User"?new List<Property>():await pr.OrderByDescending(p=>p.Id).ToListAsync(); ViewBag.Enq=await en.OrderByDescending(e=>e.Id).ToListAsync(); Favs();
  var list=await bk.OrderByDescending(b=>b.Id).ToListAsync(); ViewBag.Revenue=list.Where(b=>b.PaymentStatus=="Paid").Sum(b=>b.Amount); return View(list); } }

[Authorize] public class PaymentController : BaseC { Pay pay; Notifier n; public PaymentController(Db d,Pay p,Notifier n):base(d){pay=p;this.n=n;}
 [HttpPost] public async Task<IActionResult> Create(int id){ var b=await db.Bookings.Include(x=>x.Property).Include(x=>x.User).FirstOrDefaultAsync(x=>x.Id==id&&x.UserId==Uid); if(b==null||b.PaymentStatus=="Paid"||b.Status=="Rejected")return BadRequest();
  try{ b.OrderId=await pay.CreateOrder(b.Amount,"bk_"+b.Id); await db.SaveChangesAsync(); }catch{return StatusCode(502);}
  return Json(new{orderId=b.OrderId,key=pay.KeyId,amount=(long)(b.Amount*100),demo=pay.Demo,name=b.User.Name,email=b.User.Email,phone=b.User.Phone,desc=b.Property.Title}); }
 [HttpPost] public async Task<IActionResult> Verify([FromBody] VerifyDto d){ var b=await db.Bookings.Include(x=>x.Property).Include(x=>x.User).FirstOrDefaultAsync(x=>x.Id==d.BookingId&&x.UserId==Uid);
  if(b==null||b.OrderId!=d.OrderId||b.PaymentStatus=="Paid"||!pay.Verify(d.OrderId,d.PaymentId,d.Signature))return BadRequest();
  b.PaymentStatus="Paid";b.PaymentId=d.PaymentId;b.PaidOn=DateTime.UtcNow;b.Status="Confirmed"; await db.SaveChangesAsync();
  await n.Both(b.User,"Payment received",$"<p>We received <b>₹{b.Amount:N0}</b> for <b>{Notifier.E(b.Property.Title)}</b>. Your booking is confirmed. Payment ID: {Notifier.E(b.PaymentId)}</p>",$"Payment of Rs {b.Amount:N0} received for {b.Property.Title}. Booking confirmed.");
  await n.Both(await db.Users.FindAsync(b.Property.OwnerId),"Booking paid",$"<p><b>{Notifier.E(b.User.Name)}</b> paid ₹{b.Amount:N0} for <b>{Notifier.E(b.Property.Title)}</b>.</p>",$"{b.User.Name} paid Rs {b.Amount:N0} for {b.Property.Title}.");
  return Ok(); }
 public async Task<IActionResult> Receipt(int id){ var b=await db.Bookings.Include(x=>x.Property).Include(x=>x.User).FirstOrDefaultAsync(x=>x.Id==id); if(b==null||b.PaymentStatus!="Paid")return NotFound();
  if(!(User.IsInRole("Admin")||b.UserId==Uid||b.Property.OwnerId==Uid))return Forbid(); return View(b); } }

[Authorize(Roles="Owner,Admin")] public class PropertyController : BaseC { Img img; public PropertyController(Db d,Img i):base(d){img=i;}
 const string Fields="Id,Title,Type,Description,Address,Price,Gender,Rooms,Wifi,Food,Ac,Parking,Lat,Lng";
 bool CanEdit(Property p)=>User.IsInRole("Admin")||p.OwnerId==Uid;
 public IActionResult Create()=>View("Form",new Property());
 [HttpPost] public async Task<IActionResult> Create([Bind(Fields)] Property p,List<IFormFile> files){ p.Id=0; if(!ModelState.IsValid)return View("Form",p);
  var (saved,err)=await img.Save(files,6); if(err!=null){ModelState.AddModelError("",err);saved.ForEach(img.Delete);return View("Form",p);}
  p.OwnerId=Uid; p.Approved=User.IsInRole("Admin"); p.Images=saved.Select(s=>new PropertyImage{Path=s}).ToList(); db.Properties.Add(p); await db.SaveChangesAsync();
  TempData["Msg"]=p.Approved?"Property published.":"Property submitted. It will appear publicly after admin approval."; return RedirectToAction("Index","Dashboard"); }
 public async Task<IActionResult> Edit(int id){ var p=await Props().FirstOrDefaultAsync(x=>x.Id==id); if(p==null||!CanEdit(p))return Forbid(); return View("Form",p); }
 [HttpPost] public async Task<IActionResult> Edit([Bind(Fields)] Property m,List<IFormFile> files,int[] remove){ var p=await Props().FirstOrDefaultAsync(x=>x.Id==m.Id); if(p==null||!CanEdit(p))return Forbid();
  if(!ModelState.IsValid){m.Images=p.Images;return View("Form",m);}
  var del=p.Images.Where(i=>remove!=null&&remove.Contains(i.Id)).ToList(); var (saved,err)=await img.Save(files,6-(p.Images.Count-del.Count));
  if(err!=null){ModelState.AddModelError("",err);saved.ForEach(img.Delete);m.Images=p.Images;return View("Form",m);}
  foreach(var i in del){img.Delete(i.Path);db.PropertyImages.Remove(i);} saved.ForEach(s=>p.Images.Add(new PropertyImage{Path=s}));
  m.OwnerId=p.OwnerId;m.Approved=p.Approved;m.Created=p.Created; db.Entry(p).CurrentValues.SetValues(m); await db.SaveChangesAsync(); TempData["Msg"]="Property updated."; return RedirectToAction("Index","Dashboard"); }
 [HttpPost] public async Task<IActionResult> Delete(int id){ var p=await Props().FirstOrDefaultAsync(x=>x.Id==id); if(p!=null&&CanEdit(p)){ p.Images.ForEach(i=>img.Delete(i.Path));
  db.Bookings.RemoveRange(db.Bookings.Where(b=>b.PropertyId==id)); db.Enquiries.RemoveRange(db.Enquiries.Where(e=>e.PropertyId==id)); db.Favorites.RemoveRange(db.Favorites.Where(f=>f.PropertyId==id)); db.Properties.Remove(p); await db.SaveChangesAsync(); TempData["Msg"]="Property deleted."; }
  return RedirectToAction("Index","Dashboard"); }
 [Authorize(Roles="Admin")][HttpPost] public async Task<IActionResult> Approve(int id){ var p=await db.Properties.FindAsync(id); if(p==null)return NotFound(); p.Approved=!p.Approved; await db.SaveChangesAsync();
  if(p.Approved){ await HttpContext.RequestServices.GetRequiredService<Notifier>().Both(await db.Users.FindAsync(p.OwnerId),"Listing approved",$"<p>Your listing <b>{Notifier.E(p.Title)}</b> is now live.</p>",$"Your listing {p.Title} is now live."); }
  return RedirectToAction("Index","Dashboard"); } }
