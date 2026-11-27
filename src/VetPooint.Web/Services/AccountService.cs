using System.Data;
using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Staff;
using BusinessCore.Domain.Veterinary;
using BusinessCore.Infrastructure.Identity;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Services;

public sealed class AccountService(BusinessCoreDbContext db, UserManager<ApplicationUser> users, ClinicContext clinic)
{
    // Self-registration creates an account whose role is always "Üye" (BusinessCore Customer).
    public async Task<Result<Guid>> RegisterMemberAsync(RegisterForm form)
    {
        var bid = clinic.BusinessId;
        var email = form.Email.Trim();
        if (await users.FindByEmailAsync(email) != null)
            return Result<Guid>.Fail(Failure.Conflict, "Bu e-posta adresiyle zaten bir hesap var.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, PhoneNumber = form.Phone?.Trim() };
        var created = await users.CreateAsync(user, form.Password);
        if (!created.Succeeded)
            return Result<Guid>.Fail(Failure.Invalid, string.Join(" ", created.Errors.Select(Describe)));
        try
        {
            db.BusinessMemberships.Add(new BusinessMembership(bid, user.Id, Roles.CustomerRoleId));
            await db.SaveChangesAsync();
            db.Customers.Add(new Customer(bid, form.FullName, email, string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone, user.Id));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Result<Guid>.Success(user.Id);
        }
        catch (ArgumentException ex)
        {
            return Result<Guid>.Fail(Failure.Invalid, ex.Message.Split('\n')[0]);
        }
    }

    // Admin-created vet: account + Staff membership + staff record + profile in one transaction.
    public async Task<Result<Guid>> CreateVetAsync(VetForm form)
    {
        var bid = clinic.BusinessId;
        if (string.IsNullOrWhiteSpace(form.Email) || string.IsNullOrWhiteSpace(form.Password))
            return Result<Guid>.Fail(Failure.Invalid, "Yeni veteriner için giriş e-postası ve ilk şifre gerekli.");
        var email = form.Email.Trim();
        if (await users.FindByEmailAsync(email) != null)
            return Result<Guid>.Fail(Failure.Conflict, "Bu e-posta adresiyle zaten bir hesap var.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, PhoneNumber = form.Phone?.Trim() };
        var created = await users.CreateAsync(user, form.Password);
        if (!created.Succeeded)
            return Result<Guid>.Fail(Failure.Invalid, string.Join(" ", created.Errors.Select(Describe)));
        try
        {
            db.BusinessMemberships.Add(new BusinessMembership(bid, user.Id, Roles.StaffRoleId));
            await db.SaveChangesAsync();
            var staff = new StaffMember(bid, form.Name, user.Id);
            db.StaffMembers.Add(staff);
            await db.SaveChangesAsync();
            db.StaffProfiles.Add(new StaffProfile(bid, staff.Id, form.Title, form.Specialty, form.Phone, form.Bio));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Result<Guid>.Success(staff.Id);
        }
        catch (ArgumentException ex)
        {
            return Result<Guid>.Fail(Failure.Invalid, ex.Message.Split('\n')[0]);
        }
    }

    public async Task<Result> SaveVetProfileAsync(Guid staffId, VetForm form)
    {
        var bid = clinic.BusinessId;
        var staff = await db.StaffMembers.FirstOrDefaultAsync(s => s.BusinessId == bid && s.Id == staffId && s.ArchivedAt == null);
        if (staff == null) return Result.Fail(Failure.NotFound, "Veteriner bulunamadı.");
        try
        {
            staff.Update(form.Name);
            var profile = await db.StaffProfiles.FirstOrDefaultAsync(p => p.BusinessId == bid && p.StaffId == staffId);
            if (profile == null) db.StaffProfiles.Add(new StaffProfile(bid, staffId, form.Title, form.Specialty, form.Phone, form.Bio));
            else profile.Update(form.Title, form.Specialty, form.Phone, form.Bio);
            await db.SaveChangesAsync();
            return Result.Success;
        }
        catch (ArgumentException ex)
        {
            return Result.Fail(Failure.Invalid, ex.Message.Split('\n')[0]);
        }
    }

    public async Task<Result<Guid>> EnsureCustomerAsync(Guid userId)
    {
        var existing = await db.Customers.Where(c => c.BusinessId == clinic.BusinessId && c.UserId == userId)
            .Select(c => (Guid?)c.Id).FirstOrDefaultAsync();
        return existing is { } id ? Result<Guid>.Success(id) : Result<Guid>.Fail(Failure.NotFound, "Üye kaydı yok.");
    }

    private static string Describe(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Şifre en az 8 karakter olmalı.",
        "PasswordRequiresDigit" => "Şifre en az bir rakam içermeli.",
        "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermeli.",
        "PasswordRequiresLower" => "Şifre en az bir küçük harf içermeli.",
        "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "E-posta adresi geçersiz.",
        _ => "Hesap oluşturulamadı."
    };
}
