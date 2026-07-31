CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE TABLE guests (
    id SERIAL PRIMARY KEY,
    last_name VARCHAR(50) NOT NULL,
    first_name VARCHAR(50) NOT NULL,
    middle_name VARCHAR(50) NOT NULL,
    birthdate DATE NOT NULL,
    document_number VARCHAR(50) NOT NULL,
    is_registered BOOLEAN NOT NULL
);

CREATE TABLE guests_auth_infos (
    guest_id INT PRIMARY KEY REFERENCES guests(id),
    email   VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL
);

CREATE TABLE resources (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE,
    short_description TEXT,
    full_description TEXT,
    price_per_hour INT NOT NULL
);

CREATE TABLE images (
    id SERIAL PRIMARY KEY,
    resource_id INT NOT NULL REFERENCES resources(id) ON DELETE CASCADE,
    id_in_storage VARCHAR(255) NOT NULL,
    "order" INT NOT NULL DEFAULT 0
);

CREATE TABLE properties (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE properties_resources (
    property_id INT NOT NULL REFERENCES properties(id) ON DELETE CASCADE,
    resource_id INT NOT NULL REFERENCES resources(id) ON DELETE CASCADE,
    PRIMARY KEY (property_id, resource_id)
);

CREATE TABLE working_days (
    day DATE PRIMARY KEY
);

CREATE TABLE bookings (
    id               SERIAL PRIMARY KEY,
    resource_id      INT     NOT NULL REFERENCES resources(id),
    guest_id         INT     NOT NULL REFERENCES guests(id),
    day              DATE    NOT NULL REFERENCES working_days(day),
    time_from        TIME    NOT NULL,
    duration_minutes INT     NOT NULL,
    price            NUMERIC NOT NULL,
    CONSTRAINT chk_time_from_step  CHECK (EXTRACT(MINUTE FROM time_from) IN (0, 15, 30, 45)),
    CONSTRAINT chk_time_from_range CHECK (time_from >= '09:00' AND time_from <= '21:45'),
    CONSTRAINT chk_duration_step   CHECK (duration_minutes > 0 AND duration_minutes % 15 = 0),
    CONSTRAINT chk_duration_range  CHECK (time_from + duration_minutes * INTERVAL '1 minute' <= '22:00'),
    CONSTRAINT chk_no_overlap      EXCLUDE USING gist (
        resource_id WITH =,
        day         WITH =,
        tsrange(
            (day + time_from)::TIMESTAMP,
            (day + time_from + duration_minutes * INTERVAL '1 minute')::TIMESTAMP
        ) WITH &&
    )
);

CREATE TABLE hostess_auth_infos(
    id SERIAL PRIMARY KEY,
    login VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL
);

CREATE TABLE admin_auth_infos(
    id SERIAL PRIMARY KEY,
    login VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL
);