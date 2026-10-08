BEGIN TRANSACTION;
DROP TABLE [dbo].[account_lifecycle_history];

DROP TABLE [dbo].[agreement_acceptances];

DROP TABLE [dbo].[AspNetUserClaims];

DROP TABLE [dbo].[AspNetUserLogins];

DROP TABLE [dbo].[AspNetUserTokens];

DROP TABLE [dbo].[bill_activity];

DROP TABLE [dbo].[bill_items];

DROP TABLE [dbo].[financial_activity];

DROP TABLE [dbo].[financial_command_results];

DROP TABLE [dbo].[inquiry_activity];

DROP TABLE [dbo].[inquiry_messages];

DROP TABLE [dbo].[listing_activity];

DROP TABLE [dbo].[listing_audiences];

DROP TABLE [dbo].[listing_images];

DROP TABLE [dbo].[maintenance_updates];

DROP TABLE [dbo].[moderation_history];

DROP TABLE [dbo].[receipts];

DROP TABLE [dbo].[tenancy_activity];

DROP TABLE [dbo].[payment_allocations];

DROP TABLE [dbo].[deposit_ledger];

DROP TABLE [dbo].[prepaid_ledger];

DROP TABLE [dbo].[listing_inquiries];

DROP TABLE [dbo].[maintenance_requests];

DROP TABLE [dbo].[tenancy_agreements];

DROP TABLE [dbo].[payment_submissions];

DROP TABLE [dbo].[rental_listings];

DROP TABLE [dbo].[bills];

DROP TABLE [dbo].[tenancies];

DROP TABLE [dbo].[units];

DROP TABLE [dbo].[properties];

DROP TABLE [dbo].[AspNetUsers];

DELETE FROM [__EFMigrationsHistory]
WHERE [MigrationId] = N'20261004172636_InitialSchema';

COMMIT;
GO

