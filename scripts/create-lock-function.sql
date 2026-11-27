-- Creates the helper function BusinessCore's booking service calls.
-- Local/dev: the app connects as the database owner, so no extra grants are needed.
CREATE OR REPLACE FUNCTION public.lock_active_business(p_business_id uuid)
RETURNS boolean
LANGUAGE sql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
    SELECT archived_at IS NULL FROM public.business
    WHERE id = p_business_id FOR UPDATE
$$;
