-- Create a dedicated application role and database on first initialization.
-- The application role owns its database but is not a PostgreSQL superuser.

\getenv app_user DATABASE_USER
\getenv app_password DATABASE_PASSWORD
\getenv app_database DATABASE_NAME

SELECT format('CREATE ROLE %I LOGIN PASSWORD %L', :'app_user', :'app_password')
\gexec

SELECT format('CREATE DATABASE %I OWNER %I', :'app_database', :'app_user')
\gexec
