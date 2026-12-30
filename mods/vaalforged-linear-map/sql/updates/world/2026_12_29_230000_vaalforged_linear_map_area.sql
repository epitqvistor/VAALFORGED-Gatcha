-- The linear map is made from the mod's own graph file, by the server's level generator.
INSERT INTO server_level_areas (area_id, generated, seed_in_place_of_one) VALUES ('VaalforgedLinearMap', 1, NULL)
ON CONFLICT(area_id) DO UPDATE SET generated = 1, seed_in_place_of_one = NULL;
