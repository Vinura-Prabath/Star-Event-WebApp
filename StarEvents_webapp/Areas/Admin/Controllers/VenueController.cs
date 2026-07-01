using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventTicketing.Data;
using EventTicketing.Models;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace EventTicketing.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class VenueController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VenueController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Venue
        // If id is provided, load that venue into the form for editing.
        public async Task<IActionResult> Index(int? id)
        {
            var venues = await _context.Venues
                .OrderBy(v => v.Name)
                .ToListAsync();

            Venue formModel = new Venue();

            if (id.HasValue)
            {
                formModel = await _context.Venues.FindAsync(id.Value);
                if (formModel == null)
                {
                    TempData["Error"] = "Venue not found.";
                    return RedirectToAction(nameof(Index));
                }
            }

            ViewBag.FormModel = formModel;
            return View(venues);
        }

        // POST: Admin/Venue/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Venue venue)
        {
            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to create venue: " + (string.IsNullOrWhiteSpace(errors) ? "Invalid input." : errors);
                return RedirectToAction(nameof(Index));
            }

            try
            {
                // venue.IsActive is correctly set by model binder (true/false) because of the hidden input in the view.
                _context.Venues.Add(venue);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Venue created successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to create venue: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin/Venue/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Venue venue)
        {
            if (!ModelState.IsValid)
            {
                var errors = string.Join("; ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                TempData["Error"] = "Failed to update venue: " + (string.IsNullOrWhiteSpace(errors) ? "Invalid input." : errors);
                return RedirectToAction(nameof(Index), new { id = venue.VenueId });
            }

            var existing = await _context.Venues.FindAsync(venue.VenueId);
            if (existing == null)
            {
                TempData["Error"] = "Venue not found.";
                return RedirectToAction(nameof(Index));
            }

            // Copy fields from the submitted model (venue) to the existing entity (existing)
            existing.Name = venue.Name;
            existing.Capacity = venue.Capacity;
            existing.Address = venue.Address;
            existing.City = venue.City;
            existing.State = venue.State;
            existing.ZipCode = venue.ZipCode;
            existing.ContactPhone = venue.ContactPhone;
            existing.ContactEmail = venue.ContactEmail;
            existing.Description = venue.Description;

            // ✅ THIS LINE FIXES THE "ALWAYS INACTIVE" PROBLEM FOR UPDATES:
            existing.IsActive = venue.IsActive;

            try
            {
                _context.Venues.Update(existing);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Venue updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "Failed to update venue due to concurrency issue.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to update venue: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }


        // POST: Admin/Venue/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                TempData["Error"] = "Venue not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Venues.Remove(venue);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Venue deleted successfully!";
            }
            catch (DbUpdateException ex)
            {
                TempData["Error"] = "Failed to delete venue: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}