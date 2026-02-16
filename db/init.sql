-- ============================================
-- Elevator Control System - PostgreSQL Schema
-- ============================================

-- Create the ElevatorStates table (tracks elevator positions)
CREATE TABLE IF NOT EXISTS "ElevatorStates" (
    "Id" INTEGER PRIMARY KEY,
    "CurrentFloor" INTEGER NOT NULL DEFAULT 1,
    "CurrentDirection" INTEGER NOT NULL DEFAULT 0,
    "State" INTEGER NOT NULL DEFAULT 0,
    "PassengerCount" INTEGER NOT NULL DEFAULT 0,
    "LastUpdatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Initialize elevator states for 4 elevators
INSERT INTO "ElevatorStates" ("Id", "CurrentFloor", "CurrentDirection", "State", "PassengerCount")
VALUES (1, 1, 0, 0, 0), (2, 1, 0, 0, 0), (3, 1, 0, 0, 0), (4, 1, 0, 0, 0)
ON CONFLICT ("Id") DO NOTHING;

-- Create the ElevatorCalls table
CREATE TABLE IF NOT EXISTS "ElevatorCalls" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "OriginFloor" INTEGER NOT NULL,
    "DestinationFloor" INTEGER NOT NULL,
    "RequestedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "AssignedElevatorId" INTEGER NULL,
    "IsPickedUp" BOOLEAN NOT NULL DEFAULT FALSE,
    "IsCompleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "PickedUpAt" TIMESTAMP WITH TIME ZONE NULL,
    "CompletedAt" TIMESTAMP WITH TIME ZONE NULL
);

-- Index for querying pending calls (not completed)
CREATE INDEX IF NOT EXISTS "IX_ElevatorCalls_IsCompleted"
    ON "ElevatorCalls" ("IsCompleted");

-- Index for querying calls by assigned elevator
CREATE INDEX IF NOT EXISTS "IX_ElevatorCalls_AssignedElevatorId"
    ON "ElevatorCalls" ("AssignedElevatorId");

-- Index for history/analytics queries by date
CREATE INDEX IF NOT EXISTS "IX_ElevatorCalls_RequestedAt"
    ON "ElevatorCalls" ("RequestedAt");

-- Composite index for active calls lookup
CREATE INDEX IF NOT EXISTS "IX_ElevatorCalls_Active"
    ON "ElevatorCalls" ("AssignedElevatorId", "IsCompleted", "IsPickedUp");

-- ============================================
-- Optional: Analytics Views
-- ============================================

-- View for call statistics
CREATE OR REPLACE VIEW "CallStatistics" AS
SELECT
    DATE_TRUNC('hour', "RequestedAt") AS "Hour",
    COUNT(*) AS "TotalCalls",
    COUNT(*) FILTER (WHERE "IsCompleted" = TRUE) AS "CompletedCalls",
    AVG(EXTRACT(EPOCH FROM ("PickedUpAt" - "RequestedAt"))) AS "AvgWaitTimeSeconds",
    AVG(EXTRACT(EPOCH FROM ("CompletedAt" - "PickedUpAt"))) AS "AvgTravelTimeSeconds"
FROM "ElevatorCalls"
WHERE "RequestedAt" > CURRENT_TIMESTAMP - INTERVAL '24 hours'
GROUP BY DATE_TRUNC('hour', "RequestedAt")
ORDER BY "Hour" DESC;

-- View for elevator performance
CREATE OR REPLACE VIEW "ElevatorPerformance" AS
SELECT
    "AssignedElevatorId" AS "ElevatorId",
    COUNT(*) AS "TotalTrips",
    COUNT(*) FILTER (WHERE "IsCompleted" = TRUE) AS "CompletedTrips",
    AVG(EXTRACT(EPOCH FROM ("CompletedAt" - "RequestedAt"))) AS "AvgTotalTimeSeconds"
FROM "ElevatorCalls"
WHERE "AssignedElevatorId" IS NOT NULL
  AND "RequestedAt" > CURRENT_TIMESTAMP - INTERVAL '24 hours'
GROUP BY "AssignedElevatorId"
ORDER BY "ElevatorId";

-- ============================================
-- Cleanup function for old completed calls
-- ============================================
CREATE OR REPLACE FUNCTION purge_old_calls(days_to_keep INTEGER DEFAULT 7)
RETURNS INTEGER AS $$
DECLARE
    deleted_count INTEGER;
BEGIN
    DELETE FROM "ElevatorCalls"
    WHERE "IsCompleted" = TRUE
      AND "CompletedAt" < CURRENT_TIMESTAMP - (days_to_keep || ' days')::INTERVAL;

    GET DIAGNOSTICS deleted_count = ROW_COUNT;
    RETURN deleted_count;
END;
$$ LANGUAGE plpgsql;

-- Example usage: SELECT purge_old_calls(7);
