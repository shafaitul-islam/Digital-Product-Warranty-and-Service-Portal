// Purpose: Handles admin pages and admin actions for users, products, brands, warranties and service requests.
using DWS.DataAccess.Context;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using DWS.Entities.Enums;
using DWS.Entities.Models;
using DWS.Facade.Interfaces;
using DWS.Framework.Constants;
using DWS.Framework.Validation;
using Microsoft.AspNetCore.Identity;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DWS.Web.UI.Controllers
{
    // Handles all admin dashboard and management operations.
    [Authorize(Roles = UserRoles.Admin)]
    // Defines the AdminController type.
    public class AdminController : Controller
    {
        // Database context used to access application data.
        private readonly ApplicationDbContext _context;

        // Business service for brand operations.
        private readonly IBrandFacade _brandFacade;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        // Injects database, brand business, and Identity user services.
        public AdminController(
            ApplicationDbContext context,
            IBrandFacade brandFacade,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _brandFacade = brandFacade;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // Displays the Admin Dashboard.
        public async Task<IActionResult> Dashboard()
        {
            // Gets today's date for the dashboard counts.
            var today = DateTime.UtcNow.Date;

            // Holds the totals and chart data shown on the dashboard.
            var dashboardData = new AdminDashboardViewModel();

            // Gets the total number of user accounts.
            dashboardData.TotalUsers = await _context.Users.CountAsync();

            // Gets the total number of products.
            dashboardData.TotalProducts = await _context.Products.CountAsync();

            // Counts warranties that are active today.
            dashboardData.ActiveWarranties = await _context.Warranties
                .CountAsync(w =>
                    w.IsActive &&
                    w.StartDate <= today &&
                    w.EndDate >= today);

            // Gets the total number of service requests.
            dashboardData.TotalRequests = await _context.ServiceRequests
                .CountAsync();

            dashboardData.PendingRequests = await _context.ServiceRequests
                .CountAsync(s => s.Status == ServiceRequestStatus.Pending);

            dashboardData.InProgressRequests = await _context.ServiceRequests
                .CountAsync(s => s.Status == ServiceRequestStatus.InProgress);

            dashboardData.CompletedRequests = await _context.ServiceRequests
                .CountAsync(s => s.Status == ServiceRequestStatus.Completed);

            // Gets the five newest requests for the dashboard list.
            dashboardData.RecentServiceRequests = await _context.ServiceRequests
                .OrderByDescending(s => s.RequestDate)
                .Take(5)
                .Select(s => new RecentServiceRequestViewModel
                {
                    ServiceRequestId = s.ServiceRequestId,
                    CustomerName = s.ProductRegistration.Customer.FullName,
                    ProductName = s.ProductRegistration.Product.Name,
                    RequestDate = s.RequestDate,
                    Status = s.Status.ToString()
                })
                .ToListAsync();

            // Sets the start date for the last 12 months.
            var startDate = new DateTime(
                today.Year,
                today.Month,
                1).AddMonths(-11);

            var endDate = new DateTime(
                today.Year,
                today.Month,
                1).AddMonths(1);

            // Loads registration dates for the chart.
            var registrationDates = await _context.ProductRegistrations
                .Where(r =>
                    r.RegistrationDate >= startDate &&
                    r.RegistrationDate < endDate)
                .Select(r => r.RegistrationDate)
                .ToListAsync();

            // Counts product registrations for each month.
            var monthlyCounts = registrationDates
                .GroupBy(r => new { r.Year, r.Month })
                .ToDictionary(
                    g => (g.Key.Year, g.Key.Month),
                    g => g.Count());

            // Builds one chart value for each of the last 12 months.
            dashboardData.MonthlyWarrantyData = Enumerable.Range(0, 12)
                .Select(i =>
                {
                    var monthDate = startDate.AddMonths(i);

                    monthlyCounts.TryGetValue(
                        (monthDate.Year, monthDate.Month),
                        out var registrationCount);

                    return new MonthlyWarrantyDataViewModel
                    {
                        Month = monthDate.ToString("MMM yyyy"),
                        TotalRegistrations = registrationCount
                    };
                })
                .ToList();

            return View(dashboardData);
        }

        // Displays all products to the admin.
        public async Task<IActionResult> Products()
        {
            // Loads products for the admin product list.
            var products = await _context.Products
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new AdminProductViewModel
                {
                    ProductId = p.ProductId,
                    Name = p.Name,
                    ModelNumber = p.ModelNumber,

                    BrandName = p.Brand != null
                        ? p.Brand.Name
                        : "N/A",

                    CategoryName = p.Category != null
                        ? p.Category.Name
                        : "N/A",

                    Price = p.Price,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            return View(products);
        }

        // Displays all service requests to the admin.
        public async Task<IActionResult> ServiceRequests()
        {
            // Loads service requests for the admin list.
            var serviceRequests = await _context.ServiceRequests
                .OrderByDescending(s => s.RequestDate)
                .Select(s => new ServiceRequestItemViewModel
                {
                    ServiceRequestId = s.ServiceRequestId,

                    CustomerName = s.ProductRegistration.Customer.FullName,
                    CustomerEmail = s.ProductRegistration.Customer.Email
                        ?? string.Empty,

                    ProductName = s.ProductRegistration.Product.Name,
                    SerialNumber = s.ProductRegistration.SerialNumber,

                    IssueTitle = s.IssueTitle,
                    RequestDate = s.RequestDate,
                    Status = s.Status.ToString(),

                    AssignedStaffName = s.AssignedStaff != null
                        ? s.AssignedStaff.FullName
                        : "Not Assigned"
                })
                .ToListAsync();

            var viewModel = new AdminServiceRequestViewModel
            {
                ServiceRequests = serviceRequests
            };

            return View(viewModel);
        }

        // Displays the details of a specific service request.
        public async Task<IActionResult> Details(int id)
        {
            // Loads the request with its customer, product, and staff details.
            var request = await _context.ServiceRequests
                .Include(s => s.ProductRegistration)
                    .ThenInclude(r => r.Customer)
                .Include(s => s.ProductRegistration)
                    .ThenInclude(r => r.Product)
                .Include(s => s.AssignedStaff)
                .FirstOrDefaultAsync(s => s.ServiceRequestId == id);

            // Shows a 404 page when the request does not exist.
            if (request == null)
            {
                return NotFound();
            }

            var registration = request.ProductRegistration;

            // Finds the warranty linked to this product registration.
            var warranty = await _context.Warranties
                .FirstOrDefaultAsync(w =>
                    w.ProductRegistrationId ==
                    registration.ProductRegistrationId);

            var today = DateTime.UtcNow.Date;

            var latestPayment = await _context.Payments
                .AsNoTracking()
                .Where(payment => payment.ServiceRequestId == request.ServiceRequestId)
                .OrderByDescending(payment => payment.CreatedAt)
                .Select(payment => new
                {
                    payment.PaymentId,
                    payment.Status,
                    payment.PaidAt,
                    payment.TransactionId,
                    payment.GatewayStatus,
                    payment.BankTransactionId
                })
                .FirstOrDefaultAsync();

            var totalPaid = await _context.Payments
                .Where(payment => payment.ServiceRequestId == request.ServiceRequestId &&
                                  payment.Status == PaymentStatus.Success)
                .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;
            var effectiveCharge = request.FinalServiceCharge ?? request.ServiceCharge;

            // Prepares the data shown on the request details page.
            var viewModel = new ServiceRequestDetailsViewModel
            {
                ServiceRequestId = request.ServiceRequestId,

                CustomerName = registration.Customer.FullName,
                CustomerEmail = registration.Customer.Email
                    ?? string.Empty,

                ProductName = registration.Product.Name,
                SerialNumber = registration.SerialNumber,
                PurchaseDate = registration.PurchaseDate,

                IssueTitle = request.IssueTitle,
                IssueDescription = request.IssueDescription,
                CustomerNotes = request.CustomerNotes ?? string.Empty,
                RequestDate = request.RequestDate,
                Status = request.Status.ToString(),
                IsPhysicalDamage = request.IsPhysicalDamage,
                FinalServiceCharge = request.FinalServiceCharge,
                TotalPaid = totalPaid,
                RemainingCharge = Math.Max(0m, effectiveCharge - totalPaid),
                CashPaymentPending = latestPayment?.Status == PaymentStatus.Pending &&
                    latestPayment?.GatewayStatus == "CASH_PENDING",
                RiskPaymentPending = latestPayment?.Status == PaymentStatus.Pending &&
                    latestPayment?.GatewayStatus == "RISK_REVIEW",
                PaymentGatewayStatus = latestPayment?.GatewayStatus,
                PaymentBankTransactionId = latestPayment?.BankTransactionId,
                PaymentStatus = effectiveCharge <= 0m
                    ? "Not required"
                    : latestPayment?.GatewayStatus == "RISK_REVIEW"
                        ? "Requires admin review"
                        : totalPaid >= effectiveCharge
                            ? "Paid"
                            : latestPayment?.GatewayStatus == "CASH_PENDING"
                                ? "Cash pending confirmation"
                                : totalPaid > 0m
                                    ? "Partially paid"
                                    : latestPayment?.Status.ToString() ?? "Unpaid",
                PaymentId = latestPayment?.PaymentId,
                PaidAt = latestPayment?.PaidAt,
                PaymentTransactionId = latestPayment?.TransactionId,

                AssignedStaffName = request.AssignedStaff != null
                    ? request.AssignedStaff.FullName
                    : "Not Assigned",

                WarrantyStartDate = warranty != null
                    ? warranty.StartDate
                    : null,

                WarrantyEndDate = warranty != null
                    ? warranty.EndDate
                    : null,

                IsWarrantyActive = warranty != null
                    && warranty.IsActive
                    && warranty.StartDate <= today
                    && warranty.EndDate >= today,

                AdminRemarks = request.AdminRemarks ?? string.Empty,
                StaffNotes = request.StaffNotes ?? string.Empty
            };

            return View(viewModel);
        }

        // GET: Admin/CreateProduct
        // Displays the form for creating a new product.
        [HttpGet]
        // Handles the product creation form.
        public async Task<IActionResult> CreateProduct()
        {
            // Loads active brands and categories for the form lists.
            var viewModel = new CreateProductViewModel
            {
                Brands = await _context.Brands
                    .Where(b => b.IsActive)
                    .OrderBy(b => b.Name)
                    .Select(b => new SelectListItem
                    {
                        Value = b.BrandId.ToString(),
                        Text = b.Name
                    })
                    .ToListAsync(),

                Categories = await _context.Categories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.Name
                    })
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // POST: Admin/CreateProduct
        // Saves a new product to the database.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the product creation form.
        public async Task<IActionResult> CreateProduct(
            CreateProductViewModel model)
        {
            // Product prices are stored in decimal(18,2).
            if (!MoneyRules.HasAtMostTwoDecimalPlaces(model.Price))
            {
                ModelState.AddModelError(nameof(model.Price),
                    "Enter a product price with no more than two decimal places.");
            }

            // Checks the form before saving the product.
            if (!ModelState.IsValid)
            {
                model.Brands = await _context.Brands
                    .Where(b => b.IsActive)
                    .OrderBy(b => b.Name)
                    .Select(b => new SelectListItem
                    {
                        Value = b.BrandId.ToString(),
                        Text = b.Name
                    })
                    .ToListAsync();

                model.Categories = await _context.Categories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem
                    {
                        Value = c.CategoryId.ToString(),
                        Text = c.Name
                    })
                    .ToListAsync();

                return View(model);
            }

            var hasValidBrand = await _context.Brands.AnyAsync(brand =>
                brand.BrandId == model.BrandId && brand.IsActive);
            var hasValidCategory = await _context.Categories.AnyAsync(category =>
                category.CategoryId == model.CategoryId && category.IsActive);

            if (!hasValidBrand || !hasValidCategory)
            {
                ModelState.AddModelError(string.Empty,
                    "Please select an active brand and category.");

                model.Brands = await _context.Brands
                    .Where(brand => brand.IsActive)
                    .OrderBy(brand => brand.Name)
                    .Select(brand => new SelectListItem
                    {
                        Value = brand.BrandId.ToString(),
                        Text = brand.Name
                    })
                    .ToListAsync();

                model.Categories = await _context.Categories
                    .Where(category => category.IsActive)
                    .OrderBy(category => category.Name)
                    .Select(category => new SelectListItem
                    {
                        Value = category.CategoryId.ToString(),
                        Text = category.Name
                    })
                    .ToListAsync();

                return View(model);
            }

            // Creates a product record from the form values.
            var product = new Product
            {
                Name = model.Name.Trim(),
                ModelNumber = model.ModelNumber.Trim(),
                Description = model.Description?.Trim(),
                BrandId = model.BrandId,
                CategoryId = model.CategoryId,
                Price = model.Price,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            // Adds the new product to the database context.
            _context.Products.Add(product);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Product created successfully.";

            return RedirectToAction(nameof(Products));
        }

        // GET: Admin/BrandsCategories
        // Loads brand data through the Facade and category data through EF Core.
        public async Task<IActionResult> BrandsCategories()
        {
            var brands = await _brandFacade.GetAllAsync();

            var viewModel = new AdminBrandsCategoriesViewModel
            {
                Brands = brands
                    .Select(b => new AdminBrandViewModel
                    {
                        BrandId = b.BrandId,
                        Name = b.Name,
                        Description = b.Description,
                        IsActive = b.IsActive,
                        CreatedAt = b.CreatedAt
                    })
                    .ToList(),

                Categories = await _context.Categories
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new AdminCategoryViewModel
                    {
                        CategoryId = c.CategoryId,
                        Name = c.Name,
                        Description = c.Description,
                        IsActive = c.IsActive,
                        CreatedAt = c.CreatedAt
                    })
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: Admin/CreateBrand
        // Displays the form for creating a new brand.
        [HttpGet]
        // Handles the brand creation form.
        public IActionResult CreateBrand()
        {
            var model = new CreateBrandViewModel
            {
                IsActive = true
            };

            return View(model);
        }

        // POST: Admin/CreateBrand
        // Saves a new brand to the database.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the brand creation form.
        public async Task<IActionResult> CreateBrand(
            CreateBrandViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Creates a brand record from the form values.
            var brand = new Brand
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            // Delegates duplicate checking and persistence to the Brand Facade.
            var created = await _brandFacade.CreateAsync(brand);

            if (!created)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A brand with this name already exists.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Brand created successfully.";

            return RedirectToAction(nameof(BrandsCategories));
        }


        // GET: Admin/EditBrand
        [HttpGet]
        // Handles the brand update form.
        public async Task<IActionResult> EditBrand(int id)
        {
            var brand = (await _brandFacade.GetAllAsync())
                .FirstOrDefault(item => item.BrandId == id);

            if (brand == null)
            {
                return NotFound();
            }

            return View(new CreateBrandViewModel
            {
                BrandId = brand.BrandId,
                Name = brand.Name,
                Description = brand.Description,
                IsActive = brand.IsActive
            });
        }

        // POST: Admin/EditBrand
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the brand update form.
        public async Task<IActionResult> EditBrand(CreateBrandViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await _brandFacade.UpdateAsync(new Brand
            {
                BrandId = model.BrandId,
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IsActive = model.IsActive
            });

            if (!updated)
            {
                ModelState.AddModelError(nameof(model.Name),
                    "The brand could not be updated. Check that the name is unique.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Brand updated successfully.";
            return RedirectToAction(nameof(BrandsCategories));
        }

        // POST: Admin/ToggleBrandStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Changes whether the brand is active.
        public async Task<IActionResult> ToggleBrandStatus(int id)
        {
            var brand = (await _brandFacade.GetAllAsync())
                .FirstOrDefault(item => item.BrandId == id);

            if (brand == null)
            {
                return NotFound();
            }

            var updated = await _brandFacade.SetActiveAsync(id, !brand.IsActive);
            if (!updated)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = !brand.IsActive
                ? "Brand activated successfully."
                : "Brand deactivated successfully.";

            return RedirectToAction(nameof(BrandsCategories));
        }

        // GET: Admin/Users
        // Displays users and their assigned roles.
        public async Task<IActionResult> Users(string? searchTerm)
        {
            var userQuery = _userManager.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                userQuery = userQuery.Where(user =>
                    user.FullName.Contains(term) ||
                    (user.Email != null && user.Email.Contains(term)) ||
                    (user.PhoneNumber != null && user.PhoneNumber.Contains(term)));
            }

            var users = await userQuery
                .OrderByDescending(user => user.CreatedAt)
                .ToListAsync();

            var viewModel = new AdminUsersViewModel
            {
                SearchTerm = searchTerm
            };

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                viewModel.Users.Add(new AdminUserItemViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber ?? string.Empty,
                    Roles = string.Join(", ", roles),
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }

            return View(viewModel);
        }

        // GET: Admin/CreateStaff
        [HttpGet]
        // Handles the service staff creation form.
        public IActionResult CreateStaff()
        {
            return View(new CreateStaffViewModel());
        }

        // POST: Admin/CreateStaff
        // Creates an Identity account and assigns the Service Staff role.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the service staff creation form.
        public async Task<IActionResult> CreateStaff(CreateStaffViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.Email),
                    "An account with this email address already exists.");
                return View(model);
            }

            var staff = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(staff, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                staff, UserRoles.ServiceStaff);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(staff);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["SuccessMessage"] = "Service staff account created successfully.";
            return RedirectToAction(nameof(Users));
        }

        // POST: Admin/ToggleUserStatus
        // Activates or deactivates a user without deleting account history.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Changes whether this user account is active.
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (int.TryParse(currentUserId, out var signedInUserId)
                && signedInUserId == id)
            {
                TempData["ErrorMessage"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(Users));
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (user.IsActive && roles.Contains(UserRoles.Admin))
            {
                var admins = await _userManager.GetUsersInRoleAsync(UserRoles.Admin);
                if (admins.Count(admin => admin.IsActive) <= 1)
                {
                    TempData["ErrorMessage"] = "The last active administrator cannot be deactivated.";
                    return RedirectToAction(nameof(Users));
                }
            }

            if (user.IsActive && roles.Contains(UserRoles.ServiceStaff))
            {
                var hasOpenAssignments = await _context.ServiceRequests.AnyAsync(request =>
                    request.AssignedStaffId == user.Id &&
                    (request.Status == ServiceRequestStatus.Assigned ||
                     request.Status == ServiceRequestStatus.InProgress));

                if (hasOpenAssignments)
                {
                    TempData["ErrorMessage"] =
                        "This service staff member has open requests. Reassign or complete those requests before deactivating the account.";
                    return RedirectToAction(nameof(Users));
                }
            }

            user.IsActive = !user.IsActive;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["ErrorMessage"] = "The user account status could not be updated.";
                return RedirectToAction(nameof(Users));
            }

            if (!user.IsActive)
            {
                await _userManager.UpdateSecurityStampAsync(user);
            }

            TempData["SuccessMessage"] = user.IsActive
                ? "User activated successfully."
                : "User deactivated successfully.";

            return RedirectToAction(nameof(Users));
        }

        // GET: Admin/Registrations
        // Displays product registrations waiting for review and their current status.
        public async Task<IActionResult> Registrations()
        {
            var registrations = await _context.ProductRegistrations
                .AsNoTracking()
                .Include(registration => registration.Customer)
                .Include(registration => registration.Product)
                .OrderByDescending(registration => registration.RegistrationDate)
                .Select(registration => new AdminRegistrationItemViewModel
                {
                    ProductRegistrationId = registration.ProductRegistrationId,
                    CustomerName = registration.Customer.FullName,
                    CustomerEmail = registration.Customer.Email ?? string.Empty,
                    ProductName = registration.Product.Name,
                    ModelNumber = registration.Product.ModelNumber,
                    SerialNumber = registration.SerialNumber,
                    PurchaseDate = registration.PurchaseDate,
                    RegistrationDate = registration.RegistrationDate,
                    Status = registration.Status.ToString(),
                    AdminRemarks = registration.AdminRemarks,
                    HasWarranty = _context.Warranties.Any(warranty =>
                        warranty.ProductRegistrationId == registration.ProductRegistrationId)
                })
                .ToListAsync();

            return View(new AdminRegistrationsViewModel
            {
                Registrations = registrations
            });
        }

        // POST: Admin/ApproveRegistration
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Approves the product registration.
        public async Task<IActionResult> ApproveRegistration(int id)
        {
            var registration = await _context.ProductRegistrations
                .FirstOrDefaultAsync(item => item.ProductRegistrationId == id);

            if (registration == null)
            {
                return NotFound();
            }

            if (registration.Status != RegistrationStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending registrations can be approved.";
                return RedirectToAction(nameof(Registrations));
            }

            registration.Status = RegistrationStatus.Approved;
            registration.ReviewedById = int.TryParse(
                _userManager.GetUserId(User), out var adminId) ? adminId : null;
            registration.ReviewedAt = DateTime.UtcNow;
            registration.AdminRemarks = "Registration approved.";
            _context.Notifications.Add(new Notification
            {
                UserId = registration.CustomerId,
                Title = "Product registration approved",
                Message = $"Your registration for serial number {registration.SerialNumber} has been approved.",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product registration approved. You can now create its warranty.";
            return RedirectToAction(nameof(Registrations));
        }

        // POST: Admin/RejectRegistration
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Rejects the product registration.
        public async Task<IActionResult> RejectRegistration(int id, string? remarks)
        {
            var registration = await _context.ProductRegistrations
                .FirstOrDefaultAsync(item => item.ProductRegistrationId == id);

            if (registration == null)
            {
                return NotFound();
            }

            if (registration.Status != RegistrationStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending registrations can be rejected.";
                return RedirectToAction(nameof(Registrations));
            }

            if (string.IsNullOrWhiteSpace(remarks))
            {
                TempData["ErrorMessage"] = "A rejection reason is required.";
                return RedirectToAction(nameof(Registrations));
            }

            if (remarks.Trim().Length > 1000)
            {
                TempData["ErrorMessage"] = "The rejection reason cannot exceed 1000 characters.";
                return RedirectToAction(nameof(Registrations));
            }

            registration.Status = RegistrationStatus.Rejected;
            registration.ReviewedById = int.TryParse(
                _userManager.GetUserId(User), out var adminId) ? adminId : null;
            registration.ReviewedAt = DateTime.UtcNow;
            registration.AdminRemarks = remarks.Trim();
            _context.Notifications.Add(new Notification
            {
                UserId = registration.CustomerId,
                Title = "Product registration rejected",
                Message = $"Your registration for serial number {registration.SerialNumber} was rejected. Reason: {registration.AdminRemarks}",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product registration rejected.";
            return RedirectToAction(nameof(Registrations));
        }

        // GET: Admin/Warranties
        // Lists warranties and creates a QR code for each public verification page.
        public async Task<IActionResult> Warranties()
        {
            var warranties = await _context.Warranties
                .AsNoTracking()
                .Include(warranty => warranty.ProductRegistration)
                    .ThenInclude(registration => registration.Customer)
                .Include(warranty => warranty.ProductRegistration)
                    .ThenInclude(registration => registration.Product)
                .OrderByDescending(warranty => warranty.CreatedAt)
                .Select(warranty => new AdminWarrantyItemViewModel
                {
                    WarrantyId = warranty.WarrantyId,
                    CustomerName = warranty.ProductRegistration.Customer.FullName,
                    CustomerEmail = warranty.ProductRegistration.Customer.Email ?? string.Empty,
                    ProductName = warranty.ProductRegistration.Product.Name,
                    SerialNumber = warranty.ProductRegistration.SerialNumber,
                    StartDate = warranty.StartDate,
                    EndDate = warranty.EndDate,
                    DurationInMonths = warranty.DurationInMonths,
                    QrCodeToken = warranty.QrCodeToken,
                    IsActive = warranty.IsActive
                })
                .ToListAsync();

            foreach (var item in warranties)
            {
                // The QR code opens the public verification page for this warranty.
                item.VerificationUrl = Url.Action(
                    "Verify",
                    "Warranty",
                    new { token = item.QrCodeToken },
                    Request.Scheme) ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(item.VerificationUrl))
                {
                    // SVG stays sharp when the QR code is printed or enlarged.
                    using var qrCodeData = QRCodeGenerator.GenerateQrCode(
                        item.VerificationUrl,
                        QRCodeGenerator.ECCLevel.Q);
                    using var qrCode = new SvgQRCode(qrCodeData);
                    var svg = qrCode.GetGraphic();

                    item.QrCodeDataUri = "data:image/svg+xml;base64," +
                        Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
                }
            }

            return View(new AdminWarrantiesViewModel { Warranties = warranties });
        }

        // GET: Admin/CreateWarranty
        // Only approved registrations without a warranty are eligible.
        [HttpGet]
        // Handles warranty creation.
        public async Task<IActionResult> CreateWarranty(int? registrationId)
        {
            var model = new WarrantyFormViewModel
            {
                ProductRegistrationId = registrationId ?? 0,
                StartDate = DateTime.Today,
                DurationInMonths = 12,
                Registrations = await GetWarrantyRegistrationOptionsAsync()
            };

            return View(model);
        }

        // POST: Admin/CreateWarranty
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles warranty creation.
        public async Task<IActionResult> CreateWarranty(WarrantyFormViewModel model)
        {
            model.Registrations = await GetWarrantyRegistrationOptionsAsync();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var registration = await _context.ProductRegistrations
                .FirstOrDefaultAsync(item =>
                    item.ProductRegistrationId == model.ProductRegistrationId);

            if (registration == null || registration.Status != RegistrationStatus.Approved)
            {
                ModelState.AddModelError(nameof(model.ProductRegistrationId),
                    "A warranty can only be created for an approved registration.");
                return View(model);
            }

            if (model.StartDate.Date < registration.PurchaseDate.Date)
            {
                ModelState.AddModelError(nameof(model.StartDate),
                    "Warranty start date cannot be before the product purchase date.");
                return View(model);
            }

            if (model.StartDate.Date > DateTime.UtcNow.Date)
            {
                ModelState.AddModelError(nameof(model.StartDate),
                    "Warranty start date cannot be in the future.");
                return View(model);
            }

            var warrantyExists = await _context.Warranties.AnyAsync(item =>
                item.ProductRegistrationId == model.ProductRegistrationId);

            if (warrantyExists)
            {
                ModelState.AddModelError(nameof(model.ProductRegistrationId),
                    "A warranty already exists for this registration.");
                return View(model);
            }

            var startDate = model.StartDate.Date;
            var endDate = startDate.AddMonths(model.DurationInMonths).AddDays(-1);

            var warranty = new Warranty
            {
                ProductRegistrationId = model.ProductRegistrationId,
                StartDate = startDate,
                EndDate = endDate,
                DurationInMonths = model.DurationInMonths,
                QrCodeToken = Guid.NewGuid().ToString("N"),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Warranties.Add(warranty);
            _context.Notifications.Add(new Notification
            {
                UserId = registration.CustomerId,
                Title = "Warranty issued",
                Message = $"A {model.DurationInMonths}-month warranty has been issued for serial number {registration.SerialNumber}.",
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Warranty created successfully.";
            return RedirectToAction(nameof(Warranties));
        }

        // Loads approved registrations that do not have a warranty yet.
        private async Task<List<SelectListItem>> GetWarrantyRegistrationOptionsAsync()
        {
            return await _context.ProductRegistrations
                .AsNoTracking()
                .Where(registration =>
                    registration.Status == RegistrationStatus.Approved &&
                    !_context.Warranties.Any(warranty =>
                        warranty.ProductRegistrationId == registration.ProductRegistrationId))
                .OrderByDescending(registration => registration.RegistrationDate)
                .Select(registration => new SelectListItem
                {
                    Value = registration.ProductRegistrationId.ToString(),
                    Text = registration.SerialNumber + " - " +
                           registration.Product.Name + " - " +
                           registration.Customer.FullName
                })
                .ToListAsync();
        }

        // POST: Admin/ToggleWarrantyStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Changes whether the warranty is active.
        public async Task<IActionResult> ToggleWarrantyStatus(int id)
        {
            var warranty = await _context.Warranties.FindAsync(id);
            if (warranty == null)
            {
                return NotFound();
            }

            warranty.IsActive = !warranty.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = warranty.IsActive
                ? "Warranty activated successfully."
                : "Warranty deactivated successfully.";

            return RedirectToAction(nameof(Warranties));
        }

        // GET: Admin/UpdateServiceRequest
        [HttpGet]
        // Saves the service request changes.
        public async Task<IActionResult> UpdateServiceRequest(int id)
        {
            var request = await _context.ServiceRequests
                .Include(item => item.AssignedStaff)
                .FirstOrDefaultAsync(item => item.ServiceRequestId == id);

            if (request == null)
            {
                return NotFound();
            }

            var model = new UpdateServiceRequestViewModel
            {
                ServiceRequestId = request.ServiceRequestId,
                Status = request.Status,
                IsPhysicalDamage = request.IsPhysicalDamage,
                AssignedStaffId = request.AssignedStaffId,
                AssignedStaffName = request.AssignedStaff != null
                    ? request.AssignedStaff.FullName + " (" + request.AssignedStaff.Email + ")"
                    : "Not Assigned",
                AdminRemarks = request.AdminRemarks,
                StaffMembers = await GetStaffOptionsAsync(request.AssignedStaffId)
            };

            return View(model);
        }

        // POST: Admin/UpdateServiceRequest
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Saves the service request changes.
        public async Task<IActionResult> UpdateServiceRequest(UpdateServiceRequestViewModel model)
        {
            model.StaffMembers = await GetStaffOptionsAsync(model.AssignedStaffId);

            if (!ModelState.IsValid ||
                !Enum.IsDefined(typeof(ServiceRequestStatus), model.Status))
            {
                return View(model);
            }

            var request = await _context.ServiceRequests
                .Include(item => item.AssignedStaff)
                .FirstOrDefaultAsync(item =>
                    item.ServiceRequestId == model.ServiceRequestId);

            if (request == null)
            {
                return NotFound();
            }

            model.StaffMembers = await GetStaffOptionsAsync(request.AssignedStaffId);
            model.AssignedStaffName = request.AssignedStaff != null
                ? request.AssignedStaff.FullName + " (" + request.AssignedStaff.Email + ")"
                : "Not Assigned";

            // In Progress and Completed are controlled by the assigned service staff.
            var staffControlsCurrentStatus = request.Status is
                ServiceRequestStatus.InProgress or ServiceRequestStatus.Completed;
            var adminCanSetStatus = model.Status is
                ServiceRequestStatus.Pending or
                ServiceRequestStatus.Assigned or
                ServiceRequestStatus.Rejected or
                ServiceRequestStatus.Cancelled;

            if ((staffControlsCurrentStatus && model.Status != request.Status) ||
                (!staffControlsCurrentStatus && !adminCanSetStatus))
            {
                ModelState.AddModelError(nameof(model.Status),
                    "Admins can manage Pending and Assigned requests. Only the assigned service staff can move work to In Progress or Completed.");
                return View(model);
            }

            // Rejected and cancelled requests are closed and cannot be reopened from this form.
            if ((request.Status is ServiceRequestStatus.Rejected or ServiceRequestStatus.Cancelled) &&
                model.Status != request.Status)
            {
                ModelState.AddModelError(nameof(model.Status),
                    "Rejected or cancelled requests are closed and cannot be reopened.");
                return View(model);
            }

            // Do not change ownership after the service staff has started or completed the work.
            if (staffControlsCurrentStatus &&
                model.AssignedStaffId != request.AssignedStaffId)
            {
                ModelState.AddModelError(nameof(model.AssignedStaffId),
                    "The assigned service staff cannot be changed after work has started.");
                return View(model);
            }

            // Do not reject or cancel requests while payment attempts are pending or successful.
            if (request.Status != model.Status &&
                (model.Status is ServiceRequestStatus.Rejected or ServiceRequestStatus.Cancelled))
            {
                var hasFinancialActivity = await _context.Payments.AnyAsync(payment =>
                    payment.ServiceRequestId == request.ServiceRequestId &&
                    (payment.Status == PaymentStatus.Pending ||
                     payment.Status == PaymentStatus.Success));

                if (hasFinancialActivity)
                {
                    ModelState.AddModelError(nameof(model.Status),
                        "This request has a pending or successful payment. Resolve the payment before rejecting or cancelling the request.");
                    return View(model);
                }
            }

            // Changing physical-damage classification after an estimate or payment could invalidate the charge.
            if (model.IsPhysicalDamage != request.IsPhysicalDamage)
            {
                var classificationIsLocked =
                    (request.Status is ServiceRequestStatus.InProgress or ServiceRequestStatus.Completed) ||
                    request.ServiceCharge > 0m ||
                    request.FinalServiceCharge.HasValue ||
                    await _context.Payments.AnyAsync(payment =>
                        payment.ServiceRequestId == request.ServiceRequestId &&
                        (payment.Status == PaymentStatus.Pending ||
                         payment.Status == PaymentStatus.Success));

                if (classificationIsLocked)
                {
                    ModelState.AddModelError(nameof(model.IsPhysicalDamage),
                        "Physical-damage classification cannot be changed after an estimate or payment attempt has been recorded.");
                    return View(model);
                }
            }

            var today = DateTime.UtcNow.Date;
            var hasActiveWarranty = await _context.Warranties.AnyAsync(warranty =>
                warranty.ProductRegistrationId == request.ProductRegistrationId &&
                warranty.IsActive &&
                warranty.StartDate <= today &&
                warranty.EndDate >= today);

            var requiresPaidService = !hasActiveWarranty || model.IsPhysicalDamage;

            if (model.AssignedStaffId.HasValue)
            {
                var staff = await _userManager.FindByIdAsync(
                    model.AssignedStaffId.Value.ToString());

                if (staff == null || !staff.IsActive ||
                    !await _userManager.IsInRoleAsync(staff, UserRoles.ServiceStaff))
                {
                    ModelState.AddModelError(nameof(model.AssignedStaffId),
                        "Select a valid service staff member.");
                    return View(model);
                }
            }

            if (model.Status == ServiceRequestStatus.Assigned &&
                !model.AssignedStaffId.HasValue)
            {
                ModelState.AddModelError(nameof(model.AssignedStaffId),
                    "Assign an active service staff member before moving this request to Assigned.");
                return View(model);
            }

            if (!staffControlsCurrentStatus &&
                model.AssignedStaffId.HasValue &&
                model.Status != ServiceRequestStatus.Assigned)
            {
                ModelState.AddModelError(nameof(model.Status),
                    "Set the request status to Assigned when selecting a service staff member.");
                return View(model);
            }

            if (model.Status == ServiceRequestStatus.Rejected &&
                string.IsNullOrWhiteSpace(model.AdminRemarks))
            {
                ModelState.AddModelError(nameof(model.AdminRemarks),
                    "A reason is required when rejecting a service request.");
                return View(model);
            }

            var previousStatus = request.Status;
            var previousStaffId = request.AssignedStaffId;
            var previousPhysicalDamage = request.IsPhysicalDamage;
            var previousAdminRemarks = request.AdminRemarks ?? string.Empty;

            // The assigned service staff submits the estimate after inspecting the product.
            if (!requiresPaidService)
            {
                request.ServiceCharge = 0m;
            }

            request.IsPhysicalDamage = model.IsPhysicalDamage;
            request.Status = model.Status;
            request.AdminRemarks = string.IsNullOrWhiteSpace(model.AdminRemarks)
                ? null
                : model.AdminRemarks.Trim();

            if (model.AssignedStaffId.HasValue)
            {
                request.AssignedStaffId = model.AssignedStaffId;

                if (previousStaffId != model.AssignedStaffId)
                {
                    request.AssignedById = int.TryParse(
                        _userManager.GetUserId(User), out var adminId) ? adminId : null;
                    request.AssignedAt = DateTime.UtcNow;
                }
            }
            else
            {
                request.AssignedStaffId = null;
                request.AssignedById = null;
                request.AssignedAt = null;
            }

            // Requests returned to the queue or closed by admin should no longer remain assigned.
            if (request.Status is ServiceRequestStatus.Pending
                or ServiceRequestStatus.Rejected
                or ServiceRequestStatus.Cancelled)
            {
                request.AssignedStaffId = null;
                request.AssignedById = null;
                request.AssignedAt = null;
            }

            var assignmentChanged = previousStaffId != request.AssignedStaffId;
            var classificationChanged = previousPhysicalDamage != request.IsPhysicalDamage;
            var remarksChanged = !string.Equals(
                previousAdminRemarks,
                request.AdminRemarks ?? string.Empty,
                StringComparison.Ordinal);

            var auditDetails = new List<string>();
            var customerMessages = new List<string>();

            if (previousStatus != request.Status)
            {
                auditDetails.Add($"Status changed from {previousStatus} to {request.Status}.");
                customerMessages.Add($"Status: {request.Status}.");
            }

            if (assignmentChanged)
            {
                auditDetails.Add(request.AssignedStaffId.HasValue
                    ? $"Assigned to service staff user #{request.AssignedStaffId.Value}."
                    : "Service staff assignment was removed.");

                customerMessages.Add(request.AssignedStaffId.HasValue
                    ? "A service staff member has been assigned to your request."
                    : "Your request is no longer assigned to a service staff member and is back with the administrator.");
            }

            if (classificationChanged)
            {
                auditDetails.Add(request.IsPhysicalDamage
                    ? "Admin confirmed that the issue involves physical damage."
                    : "Admin changed the issue classification to non-physical damage.");

                customerMessages.Add(request.IsPhysicalDamage
                    ? "Admin confirmed physical damage. This service request requires paid service."
                    : "Admin updated the issue classification. The request will continue through warranty review.");
            }

            if (remarksChanged)
            {
                auditDetails.Add(string.IsNullOrWhiteSpace(request.AdminRemarks)
                    ? "Admin remarks were cleared."
                    : $"Admin remarks: {request.AdminRemarks}");

                if (!string.IsNullOrWhiteSpace(request.AdminRemarks))
                {
                    customerMessages.Add($"Admin note: {request.AdminRemarks}");
                }
                else
                {
                    customerMessages.Add("The administrator updated the remarks on your request.");
                }
            }

            var requestDetailsChanged = auditDetails.Count > 0;
            if (requestDetailsChanged)
            {
                var auditRemarks = string.Join(" | ", auditDetails);
                if (auditRemarks.Length > 1000)
                {
                    auditRemarks = auditRemarks[..1000];
                }

                _context.ServiceHistories.Add(new ServiceHistory
                {
                    ServiceRequestId = request.ServiceRequestId,
                    PreviousStatus = previousStatus,
                    NewStatus = request.Status,
                    UpdatedById = int.TryParse(
                        _userManager.GetUserId(User), out var updatedById)
                        ? updatedById
                        : null,
                    Remarks = auditRemarks,
                    UpdatedAt = DateTime.UtcNow
                });

                var registration = await _context.ProductRegistrations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.ProductRegistrationId == request.ProductRegistrationId);

                if (registration != null)
                {
                    var notificationMessage =
                        $"Admin updated service request #{request.ServiceRequestId}. " +
                        string.Join(" ", customerMessages);

                    if (notificationMessage.Length > 2000)
                    {
                        notificationMessage = notificationMessage[..2000];
                    }

                    _context.Notifications.Add(new Notification
                    {
                        UserId = registration.CustomerId,
                        Title = "Service request updated",
                        Message = notificationMessage,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                // Tell the previous technician when work is removed from their queue.
                if (assignmentChanged && previousStaffId.HasValue)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = previousStaffId.Value,
                        Title = "Service request assignment changed",
                        Message = $"Service request #{request.ServiceRequestId} is no longer assigned to you.",
                        CreatedAt = DateTime.UtcNow
                    });
                }

                if (assignmentChanged && request.AssignedStaffId.HasValue)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = request.AssignedStaffId.Value,
                        Title = "New service request assigned",
                        Message = $"Service request #{request.ServiceRequestId} has been assigned to you.",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Service request updated successfully.";
            return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
        }

        // Approves the final service charge after reviewing the actual repair condition.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinalizeServiceCharge(int serviceRequestId, decimal finalServiceCharge)
        {
            var request = await _context.ServiceRequests
                .FirstOrDefaultAsync(item => item.ServiceRequestId == serviceRequestId);

            if (request == null) return NotFound();

            if (request.Status != ServiceRequestStatus.Completed || request.ServiceCharge <= 0m ||
                request.FinalServiceCharge.HasValue)
            {
                TempData["ErrorMessage"] = "A final charge can be approved only after an estimate has been saved and before it is finalized.";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            var hasPendingPayment = await _context.Payments.AnyAsync(payment =>
                payment.ServiceRequestId == serviceRequestId && payment.Status == PaymentStatus.Pending);
            if (hasPendingPayment)
            {
                TempData["ErrorMessage"] = "Wait until the pending payment is completed or cancelled before finalizing the charge.";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            var alreadyPaid = await _context.Payments
                .Where(payment => payment.ServiceRequestId == serviceRequestId &&
                                  payment.Status == PaymentStatus.Success)
                .SumAsync(payment => (decimal?)payment.Amount) ?? 0m;

            if (!MoneyRules.HasAtMostTwoDecimalPlaces(finalServiceCharge))
            {
                TempData["ErrorMessage"] =
                    "Enter a final service charge with no more than two decimal places.";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            if (finalServiceCharge < 10m || finalServiceCharge > 500000m ||
                finalServiceCharge < alreadyPaid)
            {
                TempData["ErrorMessage"] = $"The final charge must be between BDT 10.00 and BDT 500,000.00, and cannot be below the amount already paid (BDT {alreadyPaid:N2}).";
                return RedirectToAction(nameof(Details), new { id = serviceRequestId });
            }

            request.FinalServiceCharge = finalServiceCharge;

            var registration = await _context.ProductRegistrations
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.ProductRegistrationId == request.ProductRegistrationId);

            if (registration != null)
            {
                _context.ServiceHistories.Add(new ServiceHistory
                {
                    ServiceRequestId = request.ServiceRequestId,
                    PreviousStatus = ServiceRequestStatus.Completed,
                    NewStatus = ServiceRequestStatus.Completed,
                    UpdatedById = int.TryParse(
                        _userManager.GetUserId(User), out var adminId) ? adminId : null,
                    Remarks = $"Admin approved the final service charge: BDT {finalServiceCharge:N2}.",
                    UpdatedAt = DateTime.UtcNow
                });

                _context.Notifications.Add(new Notification
                {
                    UserId = registration.CustomerId,
                    Title = "Final service charge approved",
                    Message = $"The final service charge for request #{request.ServiceRequestId} is BDT {finalServiceCharge:N2}. Any remaining balance can now be paid from your Service Requests page.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Final service charge approved. The customer has been notified.";
            return RedirectToAction(nameof(Details), new { id = serviceRequestId });
        }

        // Approves a gateway payment only after an administrator reviews a provider-validated risk flag.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRiskPayment(int paymentId)
        {
            var payment = await _context.Payments
                .Include(item => item.ServiceRequest)
                    .ThenInclude(request => request.ProductRegistration)
                .FirstOrDefaultAsync(item =>
                    item.PaymentId == paymentId &&
                    item.Status == PaymentStatus.Pending &&
                    item.GatewayStatus == "RISK_REVIEW" &&
                    item.ValidationId != null);

            if (payment == null)
            {
                TempData["ErrorMessage"] = "This payment is no longer awaiting risk review.";
                return RedirectToAction(nameof(ServiceRequests));
            }

            var request = payment.ServiceRequest;
            var chargeLimit = request.FinalServiceCharge ?? request.ServiceCharge;
            var alreadyPaid = await _context.Payments
                .Where(item => item.ServiceRequestId == request.ServiceRequestId &&
                               item.Status == PaymentStatus.Success)
                .SumAsync(item => (decimal?)item.Amount) ?? 0m;

            if (payment.CustomerId != request.ProductRegistration.CustomerId ||
                request.Status is not (
                    ServiceRequestStatus.Assigned or
                    ServiceRequestStatus.InProgress or
                    ServiceRequestStatus.Completed) ||
                payment.Amount <= 0m ||
                payment.Amount + alreadyPaid > chargeLimit)
            {
                TempData["ErrorMessage"] =
                    "The payment no longer matches the active service request balance and cannot be approved.";
                return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
            }

            payment.Status = PaymentStatus.Success;
            payment.GatewayStatus = "VALIDATED_MANUAL_REVIEW";
            payment.PaidAt = DateTime.UtcNow;

            _context.Notifications.Add(new Notification
            {
                UserId = payment.CustomerId,
                Title = "Service payment approved",
                Message = $"Your payment of BDT {payment.Amount:N2} for service request #{request.ServiceRequestId} was approved after administrator review.",
                CreatedAt = DateTime.UtcNow
            });

            _context.ServiceHistories.Add(new ServiceHistory
            {
                ServiceRequestId = request.ServiceRequestId,
                PreviousStatus = request.Status,
                NewStatus = request.Status,
                UpdatedById = int.TryParse(
                    _userManager.GetUserId(User), out var adminId) ? adminId : null,
                Remarks = $"Administrator approved payment transaction {payment.TransactionId} after risk review.",
                UpdatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Risk-reviewed payment approved and recorded.";
            return RedirectToAction(nameof(Details), new { id = request.ServiceRequestId });
        }

        // Rejects a gateway payment that an administrator does not approve after risk review.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRiskPayment(int paymentId)
        {
            var payment = await _context.Payments
                .Include(item => item.ServiceRequest)
                    .ThenInclude(request => request.ProductRegistration)
                .FirstOrDefaultAsync(item =>
                    item.PaymentId == paymentId &&
                    item.Status == PaymentStatus.Pending &&
                    item.GatewayStatus == "RISK_REVIEW");

            if (payment == null)
            {
                TempData["ErrorMessage"] = "This payment is no longer awaiting risk review.";
                return RedirectToAction(nameof(ServiceRequests));
            }

            payment.Status = PaymentStatus.Failed;
            payment.GatewayStatus = "RISK_REVIEW_REJECTED";

            _context.Notifications.Add(new Notification
            {
                UserId = payment.CustomerId,
                Title = "Service payment needs attention",
                Message = $"Your payment attempt for service request #{payment.ServiceRequestId} was not approved after review. Please contact support or try another payment method.",
                CreatedAt = DateTime.UtcNow
            });

            _context.ServiceHistories.Add(new ServiceHistory
            {
                ServiceRequestId = payment.ServiceRequestId,
                PreviousStatus = payment.ServiceRequest.Status,
                NewStatus = payment.ServiceRequest.Status,
                UpdatedById = int.TryParse(
                    _userManager.GetUserId(User), out var adminId) ? adminId : null,
                Remarks = $"Administrator rejected payment transaction {payment.TransactionId} after risk review.",
                UpdatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Risk-reviewed payment rejected. The customer can retry payment.";
            return RedirectToAction(nameof(Details), new { id = payment.ServiceRequestId });
        }

        // Confirms cash received by an administrator for an active or completed request.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmCashPayment(int paymentId)
        {
            var payment = await _context.Payments
                .Include(item => item.ServiceRequest)
                .FirstOrDefaultAsync(item =>
                    item.PaymentId == paymentId &&
                    item.Status == PaymentStatus.Pending &&
                    item.GatewayStatus == "CASH_PENDING");

            if (payment == null)
            {
                TempData["ErrorMessage"] = "This cash payment is no longer awaiting confirmation.";
                return RedirectToAction(nameof(ServiceRequests));
            }

            var chargeLimit = payment.ServiceRequest.FinalServiceCharge ?? payment.ServiceRequest.ServiceCharge;
            var alreadyPaid = await _context.Payments
                .Where(item => item.ServiceRequestId == payment.ServiceRequestId &&
                               item.Status == PaymentStatus.Success)
                .SumAsync(item => (decimal?)item.Amount) ?? 0m;

            if (payment.ServiceRequest.Status is not (
                    ServiceRequestStatus.Assigned or
                    ServiceRequestStatus.InProgress or
                    ServiceRequestStatus.Completed) ||
                payment.Amount <= 0m || alreadyPaid + payment.Amount > chargeLimit)
            {
                TempData["ErrorMessage"] = "The request must be active or completed, and the cash amount must not exceed the remaining charge.";
                return RedirectToAction(nameof(Details), new { id = payment.ServiceRequestId });
            }

            payment.Status = PaymentStatus.Success;
            payment.GatewayStatus = "CASH_RECEIVED";
            payment.PaidAt = DateTime.UtcNow;
            _context.Notifications.Add(new Notification
            {
                UserId = payment.CustomerId,
                Title = "Cash payment confirmed",
                Message = $"Your cash payment of BDT {payment.Amount:N2} for service request #{payment.ServiceRequestId} has been confirmed.",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cash payment confirmed successfully.";
            return RedirectToAction(nameof(Details), new { id = payment.ServiceRequestId });
        }

        // Loads service staff for the assignment list.
        private async Task<List<SelectListItem>> GetStaffOptionsAsync(
            int? currentStaffId = null)
        {
            var staffMembers = await _userManager.GetUsersInRoleAsync(UserRoles.ServiceStaff);

            return staffMembers
                .Where(staff => staff.IsActive || staff.Id == currentStaffId)
                .OrderBy(staff => staff.FullName)
                .Select(staff => new SelectListItem
                {
                    Value = staff.Id.ToString(),
                    Text = staff.FullName + " (" + staff.Email + ")"
                })
                .ToList();
        }

        // GET: Admin/EditProduct
        [HttpGet]
        // Handles the product update form.
        public async Task<IActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var model = new EditProductViewModel
            {
                ProductId = product.ProductId,
                Name = product.Name,
                ModelNumber = product.ModelNumber,
                Description = product.Description,
                BrandId = product.BrandId,
                CategoryId = product.CategoryId,
                Price = product.Price,
                IsActive = product.IsActive
            };

            await PopulateProductOptionsAsync(model);
            return View(model);
        }

        // POST: Admin/EditProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the product update form.
        public async Task<IActionResult> EditProduct(EditProductViewModel model)
        {
            // Product prices are stored in decimal(18,2).
            if (!MoneyRules.HasAtMostTwoDecimalPlaces(model.Price))
            {
                ModelState.AddModelError(nameof(model.Price),
                    "Enter a product price with no more than two decimal places.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateProductOptionsAsync(model);
                return View(model);
            }

            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null)
            {
                return NotFound();
            }

            var validBrand = await _context.Brands.AnyAsync(item =>
                item.BrandId == model.BrandId && item.IsActive);
            var validCategory = await _context.Categories.AnyAsync(item =>
                item.CategoryId == model.CategoryId && item.IsActive);

            if (!validBrand || !validCategory)
            {
                ModelState.AddModelError(string.Empty,
                    "Select an active brand and category.");
                await PopulateProductOptionsAsync(model);
                return View(model);
            }

            product.Name = model.Name.Trim();
            product.ModelNumber = model.ModelNumber.Trim();
            product.Description = model.Description?.Trim();
            product.BrandId = model.BrandId;
            product.CategoryId = model.CategoryId;
            product.Price = model.Price;
            product.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product updated successfully.";
            return RedirectToAction(nameof(Products));
        }

        // Loads the brand and category lists for the product form.
        private async Task PopulateProductOptionsAsync(EditProductViewModel model)
        {
            model.Brands = await _context.Brands
                .AsNoTracking()
                .Where(item => item.IsActive || item.BrandId == model.BrandId)
                .OrderBy(item => item.Name)
                .Select(item => new SelectListItem
                {
                    Value = item.BrandId.ToString(),
                    Text = item.Name,
                    Selected = item.BrandId == model.BrandId
                })
                .ToListAsync();

            model.Categories = await _context.Categories
                .AsNoTracking()
                .Where(item => item.IsActive || item.CategoryId == model.CategoryId)
                .OrderBy(item => item.Name)
                .Select(item => new SelectListItem
                {
                    Value = item.CategoryId.ToString(),
                    Text = item.Name,
                    Selected = item.CategoryId == model.CategoryId
                })
                .ToListAsync();
        }

        // POST: Admin/DeleteProduct
        // Prevents deleting products that already have customer registrations.
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Deletes a product that has no customer registrations.
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var hasRegistrations = await _context.ProductRegistrations
                .AnyAsync(registration => registration.ProductId == id);

            if (hasRegistrations)
            {
                TempData["ErrorMessage"] =
                    "This product has customer registrations and cannot be deleted. Deactivate it instead.";
                return RedirectToAction(nameof(Products));
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Product deleted successfully.";
            return RedirectToAction(nameof(Products));
        }

        // GET: Admin/CreateCategory
        [HttpGet]
        // Handles the category creation form.
        public IActionResult CreateCategory()
        {
            return View(new CategoryFormViewModel());
        }

        // POST: Admin/CreateCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the category creation form.
        public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var name = model.Name.Trim();
            var exists = await _context.Categories.AnyAsync(category =>
                category.Name.ToLower() == name.ToLower());

            if (exists)
            {
                ModelState.AddModelError(nameof(model.Name),
                    "A category with this name already exists.");
                return View(model);
            }

            _context.Categories.Add(new Category
            {
                Name = name,
                Description = model.Description?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category created successfully.";
            return RedirectToAction(nameof(BrandsCategories));
        }

        // GET: Admin/EditCategory
        [HttpGet]
        // Handles the category update form.
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(new CategoryFormViewModel
            {
                CategoryId = category.CategoryId,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            });
        }

        // POST: Admin/EditCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the category update form.
        public async Task<IActionResult> EditCategory(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = await _context.Categories.FindAsync(model.CategoryId);
            if (category == null)
            {
                return NotFound();
            }

            var name = model.Name.Trim();
            var duplicate = await _context.Categories.AnyAsync(item =>
                item.CategoryId != model.CategoryId &&
                item.Name.ToLower() == name.ToLower());

            if (duplicate)
            {
                ModelState.AddModelError(nameof(model.Name),
                    "A category with this name already exists.");
                return View(model);
            }

            category.Name = name;
            category.Description = model.Description?.Trim();
            category.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category updated successfully.";
            return RedirectToAction(nameof(BrandsCategories));
        }

        // POST: Admin/ToggleCategoryStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Changes whether the category is active.
        public async Task<IActionResult> ToggleCategoryStatus(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            category.IsActive = !category.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = category.IsActive
                ? "Category activated successfully."
                : "Category deactivated successfully.";

            return RedirectToAction(nameof(BrandsCategories));
        }

        // GET: Admin/MyProfile
        // Displays the currently signed-in administrator's profile details.
        public async Task<IActionResult> MyProfile()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            var roles = await _userManager.GetRolesAsync(currentUser);

            return View(new AdminUserItemViewModel
            {
                UserId = currentUser.Id,
                FullName = currentUser.FullName,
                Email = currentUser.Email ?? string.Empty,
                PhoneNumber = currentUser.PhoneNumber ?? string.Empty,
                Roles = string.Join(", ", roles),
                IsActive = currentUser.IsActive,
                CreatedAt = currentUser.CreatedAt
            });
        }

        // GET: Admin/ExportReport
        // Downloads current operational totals as a CSV report.
        [HttpGet]
        // Prepares the CSV report for download.
        public async Task<IActionResult> ExportReport()
        {
            var today = DateTime.UtcNow.Date;
            var reportRows = new[]
            {
                ("Metric", "Value"),
                ("Report Generated (UTC)", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")),
                ("Total Users", (await _context.Users.CountAsync()).ToString()),
                ("Active Users", (await _context.Users.CountAsync(user => user.IsActive)).ToString()),
                ("Total Products", (await _context.Products.CountAsync()).ToString()),
                ("Active Products", (await _context.Products.CountAsync(product => product.IsActive)).ToString()),
                ("Total Registrations", (await _context.ProductRegistrations.CountAsync()).ToString()),
                ("Pending Registrations", (await _context.ProductRegistrations.CountAsync(item => item.Status == RegistrationStatus.Pending)).ToString()),
                ("Approved Registrations", (await _context.ProductRegistrations.CountAsync(item => item.Status == RegistrationStatus.Approved)).ToString()),
                ("Rejected Registrations", (await _context.ProductRegistrations.CountAsync(item => item.Status == RegistrationStatus.Rejected)).ToString()),
                ("Total Warranties", (await _context.Warranties.CountAsync()).ToString()),
                ("Active Warranties", (await _context.Warranties.CountAsync(item => item.IsActive && item.StartDate <= today && item.EndDate >= today)).ToString()),
                ("Expired Warranties", (await _context.Warranties.CountAsync(item => item.EndDate < today)).ToString()),
                ("Total Service Requests", (await _context.ServiceRequests.CountAsync()).ToString()),
                ("Pending Service Requests", (await _context.ServiceRequests.CountAsync(item => item.Status == ServiceRequestStatus.Pending)).ToString()),
                ("Completed Service Requests", (await _context.ServiceRequests.CountAsync(item => item.Status == ServiceRequestStatus.Completed)).ToString())
            };

            var csv = new StringBuilder();
            foreach (var row in reportRows)
            {
                csv.Append('"').Append(row.Item1.Replace("\"", "\"\""))
                    .Append("\",\"")
                    .Append(row.Item2.Replace("\"", "\"\""))
                    .AppendLine("\"");
            }

            var bytes = System.Text.Encoding.UTF8.GetPreamble()
                .Concat(System.Text.Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();

            return File(bytes, "text/csv; charset=utf-8",
                $"dws-admin-report-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
        }

        // GET: Admin/EditProfile
        [HttpGet]
        // Handles the admin profile update form.
        public async Task<IActionResult> EditProfile()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            return View(new AdminProfileEditViewModel
            {
                FullName = currentUser.FullName,
                PhoneNumber = currentUser.PhoneNumber
            });
        }

        // POST: Admin/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the admin profile update form.
        public async Task<IActionResult> EditProfile(AdminProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            currentUser.FullName = model.FullName.Trim();
            currentUser.PhoneNumber = model.PhoneNumber?.Trim();

            var result = await _userManager.UpdateAsync(currentUser);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(MyProfile));
        }

        // GET: Admin/ChangePassword
        [HttpGet]
        // Handles the admin password change form.
        public IActionResult ChangePassword()
        {
            return View(new AdminChangePasswordViewModel());
        }

        // POST: Admin/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Handles the admin password change form.
        public async Task<IActionResult> ChangePassword(AdminChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Challenge();
            }

            var result = await _userManager.ChangePasswordAsync(
                currentUser, model.CurrentPassword, model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            await _signInManager.RefreshSignInAsync(currentUser);
            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(MyProfile));
        }

        // GET: Admin/Notifications
        // Displays only notifications belonging to the signed-in administrator.
        [HttpGet]
        // Loads notifications for the signed-in admin.
        public async Task<IActionResult> Notifications()
        {
            var userId = int.Parse(_userManager.GetUserId(User)!);
            var notifications = await _context.Notifications
                .AsNoTracking()
                .Where(notification => notification.UserId == userId)
                .OrderByDescending(notification => notification.CreatedAt)
                .Take(100)
                .ToListAsync();

            return View(notifications);
        }

        // POST: Admin/MarkNotificationRead
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Marks the selected notification as read.
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var userId = int.Parse(_userManager.GetUserId(User)!);
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(item =>
                    item.NotificationId == id && item.UserId == userId);

            if (notification == null)
            {
                return NotFound();
            }

            notification.IsRead = true;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Notification marked as read.";
            return RedirectToAction(nameof(Notifications));
        }

        // GET: Admin/Settings
        // Displays connection health and the configured application role names.
        public async Task<IActionResult> Settings()
        {
            bool databaseConnected;

            try
            {
                databaseConnected = await _context.Database.CanConnectAsync();
            }
            catch
            {
                databaseConnected = false;
            }

            ViewBag.DatabaseConnected = databaseConnected;
            ViewBag.ApplicationRoles = new[]
            {
                UserRoles.Admin,
                UserRoles.Customer,
                UserRoles.ServiceStaff
            };

            return View();
        }

        // GET: Admin/Reports
        // Provides live operational totals from the database.
        public async Task<IActionResult> Reports()
        {
            var today = DateTime.UtcNow.Date;
            var model = new AdminReportsViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                ActiveUsers = await _context.Users.CountAsync(user => user.IsActive),
                TotalProducts = await _context.Products.CountAsync(),
                ActiveProducts = await _context.Products.CountAsync(product => product.IsActive),
                TotalRegistrations = await _context.ProductRegistrations.CountAsync(),
                PendingRegistrations = await _context.ProductRegistrations.CountAsync(
                    item => item.Status == RegistrationStatus.Pending),
                ApprovedRegistrations = await _context.ProductRegistrations.CountAsync(
                    item => item.Status == RegistrationStatus.Approved),
                RejectedRegistrations = await _context.ProductRegistrations.CountAsync(
                    item => item.Status == RegistrationStatus.Rejected),
                TotalWarranties = await _context.Warranties.CountAsync(),
                ActiveWarranties = await _context.Warranties.CountAsync(
                    item => item.IsActive && item.StartDate <= today && item.EndDate >= today),
                ExpiredWarranties = await _context.Warranties.CountAsync(
                    item => item.EndDate < today),
                TotalServiceRequests = await _context.ServiceRequests.CountAsync(),
                PendingServiceRequests = await _context.ServiceRequests.CountAsync(
                    item => item.Status == ServiceRequestStatus.Pending),
                CompletedServiceRequests = await _context.ServiceRequests.CountAsync(
                    item => item.Status == ServiceRequestStatus.Completed)
            };

            return View(model);
        }
    }
}