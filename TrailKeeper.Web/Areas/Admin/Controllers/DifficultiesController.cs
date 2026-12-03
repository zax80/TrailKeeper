using Microsoft.AspNetCore.Mvc;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Web.ViewModels.Admin;

namespace TrailKeeper.Web.Areas.Admin.Controllers;

public class DifficultiesController : AdminBaseController
{
    private readonly IDifficultyService difficultyService;

    public DifficultiesController(IDifficultyService difficultyService)
    {
        this.difficultyService = difficultyService;
    }

    public async Task<IActionResult> Index()
    {
        var difficulties = await difficultyService.GetAllAsync();
        return View(difficulties);
    }

    public IActionResult Create()
    {
        return View(new DifficultyFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(DifficultyFormViewModel model)
    {
        if (ModelState.IsValid && await difficultyService.NameExistsAsync(model.Name.Trim()))
        {
            ModelState.AddModelError(nameof(model.Name), "A difficulty with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await difficultyService.CreateAsync(model);
        TempData["Success"] = "Difficulty added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await difficultyService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, DifficultyFormViewModel model)
    {
        if (ModelState.IsValid && await difficultyService.NameExistsAsync(model.Name.Trim(), id))
        {
            ModelState.AddModelError(nameof(model.Name), "A difficulty with this name already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool updated = await difficultyService.UpdateAsync(id, model);
        if (!updated)
        {
            return NotFound();
        }

        TempData["Success"] = "Difficulty updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var model = await difficultyService.GetForDeleteAsync(id);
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
        DeleteResult result = await difficultyService.DeleteAsync(id);

        if (result == DeleteResult.NotFound)
        {
            return NotFound();
        }

        if (result == DeleteResult.InUse)
        {
            var model = await difficultyService.GetForDeleteAsync(id);
            return View(model);
        }

        TempData["Success"] = "Difficulty deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}