using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

public class HomeController : BaseC
{
    private readonly Ai _ai;

    public HomeController(Db d, Ai a) : base(d)
    {
        _ai = a;
    }

    public async Task<IActionResult> Index(
        string q,
        string type,
        decimal? max,
        string gender,
        string sort,
        int page = 1,
        bool wifi = false,
        bool food = false,
        bool ac = false)
    {
        var r = Props().Where(p => p.Approved);

        if (!string.IsNullOrWhiteSpace(q))
            r = r.Where(p =>
                p.Title.Contains(q) ||
                p.Address.Contains(q) ||
                p.Description.Contains(q));

        if (!string.IsNullOrEmpty(type))
            r = r.Where(p => p.Type == type);

        if (max.HasValue)
            r = r.Where(p => p.Price <= max.Value);

        if (!string.IsNullOrEmpty(gender))
            r = r.Where(p =>
                p.Gender == gender || p.Gender == "Any");

        if (wifi) r = r.Where(p => p.Wifi);
        if (food) r = r.Where(p => p.Food);
        if (ac) r = r.Where(p => p.Ac);

        r = sort switch
        {
            "low" => r.OrderBy(p => p.Price),
            "high" => r.OrderByDescending(p => p.Price),
            _ => r.OrderByDescending(p => p.Id)
        };

        int total = await r.CountAsync();
        const int sz = 9;

        int pages = Math.Max(
            1,
            (int)Math.Ceiling(total / (double)sz));

        page = Math.Clamp(page, 1, pages);

        ViewBag.Page = page;
        ViewBag.Pages = pages;
        ViewBag.Total = total;

        Favs();

        var result = await r
            .Skip((page - 1) * sz)
            .Take(sz)
            .ToListAsync();

        return View(result);
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = await Props()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (p == null)
            return NotFound();

        bool mine = User.Identity.IsAuthenticated &&
            (User.IsInRole("Admin") || p.OwnerId == Uid);

        if (!p.Approved && !mine)
            return NotFound();

        ViewBag.CanReview =
            User.Identity.IsAuthenticated &&
            await db.Bookings.AnyAsync(b =>
                b.PropertyId == id &&
                b.UserId == Uid &&
                b.PaymentStatus == "Paid");

        Favs();

        return View(p);
    }

    public IActionResult Map()
    {
        return View();
    }

    public IActionResult Recommend()
    {
        return View(new RecVm());
    }

    [HttpPost]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> Recommend(RecVm v)
    {
        if (!ModelState.IsValid)
            return View(v);

        var ps = await Props()
            .Where(p => p.Approved)
            .Take(60)
            .ToListAsync();

        var (recs, usedAi) = await _ai.Recommend(v, ps);

        v.UsedAi = usedAi;

        v.Results = recs.Select(r =>
            (ps.First(p => p.Id == r.Id), r))
            .ToList();

        Favs();

        return View(v);
    }

    public IActionResult Error(int? code)
    {
        return View(code);
    }
}

}

