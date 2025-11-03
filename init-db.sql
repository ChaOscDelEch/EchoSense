-- Initialize EchoSense database
-- This script runs when the PostgreSQL container starts for the first time

-- Enable UUID generation
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Create database if it doesn't exist
-- (Note: The database is already created by POSTGRES_DB environment variable)

-- Set timezone to UTC
SET timezone TO 'UTC';

-- Create initial admin user (optional)
-- This will be handled by the application's user registration