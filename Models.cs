using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
public class User { public int Id{get;set;} [Required,StringLength(80)] public string Name{get;set;} [Required,EmailAddress,StringLength(120)] public string Email{get;set;} [StringLength(20)] public string Phone{get;set;}
 public string PasswordHash{get;set;} public string Role{get;set;}="User"; public int Failed{get;set;} public DateTime? LockedUntil{get;set;} public DateTime Created{get;set;}=DateTime.UtcNow; }
public class Property { public int Id{get;set;}
 [Required,StringLength(120,MinimumLength=5)] public string Title{get;set;} [Required] public string Type{get;set;}="Hostel";
 [Required,StringLength(2000,MinimumLength=20,ErrorMessage="Description must be at least 20 characters.")] public string Description{get;set;} [Required,StringLength(250)] public string Address{get;set;}
 [Range(500,200000,ErrorMessage="Price must be between 500 and 200000.")] public decimal Price{get;set;}=3000; [Required] public string Gender{get;set;}="Any"; [Range(1,500)] public int Rooms{get;set;}=1;
 public bool Wifi{get;set;} public bool Food{get;set;} public bool Ac{get;set;} public bool Parking{get;set;} [Range(-90,90)] public double Lat{get;set;}=16.2250; [Range(-180,180)] public double Lng{get;set;}=74.3450;
 public int OwnerId{get;set;} public bool Approved{get;set;} public DateTime Created{get;set;}=DateTime.UtcNow;
 public List<PropertyImage> Images{get;set;}=new(); public List<Review> Reviews{get;set;}=new();
 public string Cover=>Images?.FirstOrDefault()?.Url??""; public double Avg=>Reviews!=null&&Reviews.Count>0?Math.Round(Reviews.Average(r=>r.Rating),1):0; }
public class PropertyImage { public int Id{get;set;} public int PropertyId{get;set;} public string Path{get;set;} public string Url=>Path!=null&&Path.StartsWith("http")?Path:"/uploads/"+Path; }
public class Booking { public int Id{get;set;} public int PropertyId{get;set;} public Property Property{get;set;} public int UserId{get;set;} public User User{get;set;} public DateTime FromDate{get;set;} public int Months{get;set;}=1;
 public decimal Amount{get;set;} public string Status{get;set;}="Pending"; public string PaymentStatus{get;set;}="Unpaid"; public string OrderId{get;set;} public string PaymentId{get;set;} public DateTime? PaidOn{get;set;} public DateTime Created{get;set;}=DateTime.UtcNow; }
public class Enquiry { public int Id{get;set;} public int PropertyId{get;set;} public Property Property{get;set;} public int UserId{get;set;} public string Name{get;set;} public string Message{get;set;} public DateTime Created{get;set;}=DateTime.UtcNow; }
public class Favorite { public int Id{get;set;} public int PropertyId{get;set;} public Property Property{get;set;} public int UserId{get;set;} }
public class Review { public int Id{get;set;} public int PropertyId{get;set;} public int UserId{get;set;} public string UserName{get;set;} public int Rating{get;set;} public string Comment{get;set;} public DateTime Created{get;set;}=DateTime.UtcNow; }
public class LoginVm { [Required,EmailAddress] public string Email{get;set;} [Required] public string Password{get;set;} public string ReturnUrl{get;set;} }
public class RegisterVm { [Required,StringLength(80,MinimumLength=2)] public string Name{get;set;} [Required,EmailAddress,StringLength(120)] public string Email{get;set;}
 [Required,RegularExpression(@"^[6-9]\d{9}$",ErrorMessage="Enter a valid 10-digit Indian mobile number.")] public string Phone{get;set;}
 [Required,RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,64}$",ErrorMessage="Password needs 8+ characters with upper, lower case and a digit.")] public string Password{get;set;}
 [Required,Compare("Password",ErrorMessage="Passwords do not match.")] public string ConfirmPassword{get;set;} public string Role{get;set;}="User"; }
public class Db : DbContext { public Db(DbContextOptions<Db> o):base(o){}
 public DbSet<User> Users{get;set;} public DbSet<Property> Properties{get;set;} public DbSet<PropertyImage> PropertyImages{get;set;} public DbSet<Booking> Bookings{get;set;} public DbSet<Enquiry> Enquiries{get;set;} public DbSet<Favorite> Favorites{get;set;} public DbSet<Review> Reviews{get;set;}
 protected override void ConfigureConventions(ModelConfigurationBuilder b){ b.Properties<decimal>().HavePrecision(18,2); }
 protected override void OnModelCreating(ModelBuilder m){ m.Entity<User>().HasIndex(u=>u.Email).IsUnique(); } }
public static class Seed { public static void Run(Db db,IPasswordHasher<User> ph){ if(db.Users.Any())return;
 User U(string n,string e,string p,string r,string pw){ var u=new User{Name=n,Email=e,Phone=p,Role=r}; u.PasswordHash=ph.HashPassword(u,pw); return u; }
 db.Users.AddRange(U("Admin","admin@demo.com","9000000001","Admin","Admin@123"),U("Owner Demo","owner@demo.com","9000000002","Owner","Owner@123"),U("Student Demo","user@demo.com","9000000003","User","User@123")); db.SaveChanges();
 var o=db.Users.First(u=>u.Role=="Owner").Id; var s=db.Users.First(u=>u.Role=="User"); string I="https://images.unsplash.com/";
 Property P(string t,string ty,string a,decimal pr,string g,int rm,bool w,bool f,bool ac,bool pk,string d,string img,double la,double ln)=>new Property{Title=t,Type=ty,Address=a,Price=pr,Gender=g,Rooms=rm,Wifi=w,Food=f,Ac=ac,Parking=pk,Description=d,OwnerId=o,Lat=la,Lng=ln,Approved=true,Images=new(){new PropertyImage{Path=I+img+"?w=900"}}};
 db.Properties.AddRange(
  P("Sai Boys Hostel","Hostel","Near Bus Stand, Gadhinglaj",3500,"Boys",12,true,true,false,false,"Student-friendly hostel with mess, study hall, 24x7 water and strict security.","photo-1555854877-bab0e564b8d5",16.2262,74.3431),
  P("Shivneri Girls Hostel","Hostel","College Road, Gadhinglaj",4000,"Girls",10,true,true,false,false,"Safe hostel with CCTV, resident warden and homely food for girl students.","photo-1522708323590-d24dbb6b0267",16.2210,74.3480),
  P("Green Valley PG","PG","Nesari Road, Gadhinglaj",5500,"Any",6,true,false,true,true,"Premium AC PG rooms with parking, ideal for working professionals.","photo-1502672260266-1c1ef2d93688",16.2290,74.3390),
  P("Om 1BHK Flat","Flat","Market Yard, Gadhinglaj",7000,"Any",1,false,false,false,true,"Spacious 1BHK flat close to the market, ideal for small families.","photo-1560448204-e02f11c3d0e2",16.2230,74.3500),
  P("Campus Budget Rooms","Room","Near MIDC, Gadhinglaj",2500,"Boys",8,true,false,false,false,"Low-budget shared rooms near MIDC and nearby colleges.","photo-1536376072261-38c75010e6c9",16.2180,74.3560)); db.SaveChanges();
 foreach(var p in db.Properties.Take(3).ToList()) db.Reviews.Add(new Review{PropertyId=p.Id,UserId=s.Id,UserName=s.Name,Rating=4+(p.Id%2),Comment="Clean rooms, helpful owner and great location."}); db.SaveChanges(); } }
