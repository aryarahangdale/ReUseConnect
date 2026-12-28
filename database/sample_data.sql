-- ReUseConnect Sample Data (SQL Server)
-- Run AFTER database/schema.sql and after starting the app once so SeedData.cs creates the BCrypt users & roles.
-- IMPORTANT: Verify the 5 enum integer values below against Models/Enums/ProjectEnums.cs before executing.

SET NOCOUNT ON;

DECLARE @SellType INT = 0;         -- Verify ListingType.Sell
DECLARE @DonateType INT = 1;       -- Verify ListingType.Donate
DECLARE @AvailableStatus INT = 0;  -- Verify ProductStatus.Available
DECLARE @PendingStatus INT = 0;    -- Verify VerificationStatus.Pending
DECLARE @VerifiedStatus INT = 1;   -- Verify VerificationStatus.Verified

-- 1. Seed Categories (matches SeedData.cs)
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Medical Equipment')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Medical Equipment', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Furniture')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Furniture', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Electronics')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Electronics', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Clothing')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Clothing', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Books & Education')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Books & Education', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Household Items')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Household Items', 1);
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = N'Others')
    INSERT INTO Categories (Name, IsActive) VALUES (N'Others', 1);

-- 2. Lookup Seeded Users (created with BCrypt hashes by SeedData.cs on app startup)
DECLARE @IndividualId NVARCHAR(450)  = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = N'Arya@gmail.com');
DECLARE @VerifiedNgoId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = N'Anushree@gmail.com');
DECLARE @PendingNgoId NVARCHAR(450)  = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = N'Bhagyashree@gmail.com');

-- 3. Sample NGO Organizations
IF @VerifiedNgoId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Organizations WHERE UserId = @VerifiedNgoId)
BEGIN
    INSERT INTO Organizations (UserId, OrganizationName, RegistrationNumber, Address, DocumentPath, VerificationStatus)
    VALUES (@VerifiedNgoId, N'Hope Care Foundation', N'NGO-DEMO-1001', N'12 Civil Lines, Main Avenue', N'', @VerifiedStatus);
END

IF @PendingNgoId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Organizations WHERE UserId = @PendingNgoId)
BEGIN
    INSERT INTO Organizations (UserId, OrganizationName, RegistrationNumber, Address, DocumentPath, VerificationStatus)
    VALUES (@PendingNgoId, N'GreenBridge Trust', N'NGO-DEMO-1002', N'45 Station Road, Block B', N'', @PendingStatus);
END

-- 4. Sample Product Listings
DECLARE @FurnitureCatId INT = (SELECT TOP 1 Id FROM Categories WHERE Name = N'Furniture');
DECLARE @BooksCatId INT     = (SELECT TOP 1 Id FROM Categories WHERE Name = N'Books & Education');
DECLARE @MedicalCatId INT   = (SELECT TOP 1 Id FROM Categories WHERE Name = N'Medical Equipment');

IF @IndividualId IS NOT NULL AND @FurnitureCatId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Products WHERE ProductName = N'Study Desk Chair')
BEGIN
    INSERT INTO Products
        (ProductName, ProductType, CategoryId, Description, OwnerId, ListingType, Price, Quantity, Condition, Location, ImagePath, Status, CreatedAt)
    VALUES
        (N'Study Desk Chair', N'Chair', @FurnitureCatId,
         N'Sturdy wooden study chair in good condition, minor scuffs on the armrests.',
         @IndividualId, @SellType, 1200.00, 1, N'Good', N'Sector 4, Main Road', N'', @AvailableStatus, GETUTCDATE());
END

IF @IndividualId IS NOT NULL AND @BooksCatId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Products WHERE ProductName = N'Class 12 Science Textbooks')
BEGIN
    INSERT INTO Products
        (ProductName, ProductType, CategoryId, Description, OwnerId, ListingType, Price, Quantity, Condition, Location, ImagePath, Status, CreatedAt)
    VALUES
        (N'Class 12 Science Textbooks', N'Books', @BooksCatId,
         N'Complete Physics, Chemistry, and Maths textbook bundle ready for student reuse.',
         @IndividualId, @DonateType, NULL, 6, N'Like New', N'Sector 4, Main Road', N'', @AvailableStatus, GETUTCDATE());
END

IF @IndividualId IS NOT NULL AND @MedicalCatId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Products WHERE ProductName = N'Manual Wheelchair')
BEGIN
    INSERT INTO Products
        (ProductName, ProductType, CategoryId, Description, OwnerId, ListingType, Price, Quantity, Condition, Location, ImagePath, Status, CreatedAt)
    VALUES
        (N'Manual Wheelchair', N'Mobility Aid', @MedicalCatId,
         N'Foldable manual wheelchair, brakes and tires checked recently.',
         @IndividualId, @DonateType, NULL, 1, N'Good', N'Sector 4, Main Road', N'', @AvailableStatus, GETUTCDATE());
END