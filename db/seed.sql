-- ============================================
-- Elevator Control System - Sample Test Data
-- Run this after init.sql to populate test data
-- ============================================

-- Insert sample completed calls for analytics demo
INSERT INTO "ElevatorCalls"
    ("Id", "OriginFloor", "DestinationFloor", "RequestedAt", "AssignedElevatorId", "IsPickedUp", "IsCompleted", "PickedUpAt", "CompletedAt")
VALUES
    -- Elevator 1 trips
    (gen_random_uuid(), 1, 5, NOW() - INTERVAL '2 hours', 1, TRUE, TRUE, NOW() - INTERVAL '2 hours' + INTERVAL '30 seconds', NOW() - INTERVAL '2 hours' + INTERVAL '90 seconds'),
    (gen_random_uuid(), 5, 10, NOW() - INTERVAL '1 hour 45 minutes', 1, TRUE, TRUE, NOW() - INTERVAL '1 hour 45 minutes' + INTERVAL '20 seconds', NOW() - INTERVAL '1 hour 45 minutes' + INTERVAL '80 seconds'),
    (gen_random_uuid(), 10, 1, NOW() - INTERVAL '1 hour 30 minutes', 1, TRUE, TRUE, NOW() - INTERVAL '1 hour 30 minutes' + INTERVAL '15 seconds', NOW() - INTERVAL '1 hour 30 minutes' + INTERVAL '120 seconds'),

    -- Elevator 2 trips
    (gen_random_uuid(), 3, 8, NOW() - INTERVAL '1 hour 50 minutes', 2, TRUE, TRUE, NOW() - INTERVAL '1 hour 50 minutes' + INTERVAL '25 seconds', NOW() - INTERVAL '1 hour 50 minutes' + INTERVAL '85 seconds'),
    (gen_random_uuid(), 8, 2, NOW() - INTERVAL '1 hour 20 minutes', 2, TRUE, TRUE, NOW() - INTERVAL '1 hour 20 minutes' + INTERVAL '35 seconds', NOW() - INTERVAL '1 hour 20 minutes' + INTERVAL '100 seconds'),

    -- Elevator 3 trips
    (gen_random_uuid(), 2, 7, NOW() - INTERVAL '1 hour 10 minutes', 3, TRUE, TRUE, NOW() - INTERVAL '1 hour 10 minutes' + INTERVAL '40 seconds', NOW() - INTERVAL '1 hour 10 minutes' + INTERVAL '90 seconds'),
    (gen_random_uuid(), 7, 4, NOW() - INTERVAL '50 minutes', 3, TRUE, TRUE, NOW() - INTERVAL '50 minutes' + INTERVAL '18 seconds', NOW() - INTERVAL '50 minutes' + INTERVAL '60 seconds'),

    -- Elevator 4 trips
    (gen_random_uuid(), 1, 10, NOW() - INTERVAL '40 minutes', 4, TRUE, TRUE, NOW() - INTERVAL '40 minutes' + INTERVAL '22 seconds', NOW() - INTERVAL '40 minutes' + INTERVAL '130 seconds'),
    (gen_random_uuid(), 6, 1, NOW() - INTERVAL '20 minutes', 4, TRUE, TRUE, NOW() - INTERVAL '20 minutes' + INTERVAL '28 seconds', NOW() - INTERVAL '20 minutes' + INTERVAL '80 seconds');

-- Verify data was inserted
SELECT 'Sample data inserted successfully. Statistics:' AS message;
SELECT * FROM "CallStatistics";
SELECT * FROM "ElevatorPerformance";
