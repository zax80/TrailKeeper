using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

public class RegionsController : AdminBaseController
{
    private readonly IRegionService regionService;

    public RegionsController(IRegionService regionService)
    {
        this.regionService = regionService;
    }

    public async Task<IActionResult> Index()
    {
        var regions = await regionService.GetAllAsync();
        return View(regions);
    }

    public IActionResult Create()
    {
        return View(new RegionFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(RegionFormViewModel model)
    {
        if (ModelState.IsValid && await regionService.NameExistsAsync(model.Name.Trim()))
        {
            ModelState.AddModelError(nameof(model.Name), "A region with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await regionService.CreateAsync(model);
        TempData["Success"] = "Region added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await regionService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, RegionFormViewModel model)
    {
        if (ModelState.IsValid && await regionService.NameExistsAsync(model.Name.Trim(), id))
        {
            ModelState.AddModelError(nameof(model.Name), "A region with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool updated = await regionService.UpdateAsync(id, model);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Region updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var model = await regionService.GetForDeleteAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        DeleteResult result = await regionService.DeleteAsync(id);

        if (result == DeleteResult.NotFound)
        {
            return NotFound();
        }

        if (result == DeleteResult.InUse)
        {
            var model = await regionService.GetForDeleteAsync(id);
            return View(model);
        }

        TempData["Success"] = "Region deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}