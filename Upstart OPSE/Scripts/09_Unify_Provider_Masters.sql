/*
  OBSOLETE — DO NOT RUN.

  This intermediate script created SETUP_PROVIDER_MASTER / SETUP_PROVIDER_LISTINGS.
  The project now uses one master table per role with LISTINGS_JSON:
    SETUP_MENTOR_MASTER
    SETUP_VENDOR_MASTER
    SETUP_MARKETING_MASTER
    SETUP_COURIOR_MASTER

  Use instead:
    Scripts/05_Setup_Providers.sql   (create current schema)
    Scripts/10_Role_Master_Tables.sql (migrate legacy data)
*/
PRINT '09_Unify_Provider_Masters.sql is obsolete. Run 05_Setup_Providers.sql / 10_Role_Master_Tables.sql instead.';
GO
