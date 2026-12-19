import sys
import unittest
from pathlib import Path
from unittest.mock import patch

from fastapi.testclient import TestClient

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "fastapi-app"))
import main


class ApiContractTests(unittest.TestCase):
    def setUp(self):
        self.keys = patch.object(main, "API_KEYS", ["ci-test-key"])
        self.rate_state = patch.object(main, "_rate_state", {})
        self.keys.start()
        self.rate_state.start()
        self.addCleanup(self.keys.stop)
        self.addCleanup(self.rate_state.stop)
        self.client = TestClient(main.app)
        self.addCleanup(self.client.close)
        self.request = {
            "waypoints": [[51.5, -0.12]],
            "profile": "foot",
            "target_distance_m": 5000,
            "loop": True,
            "allowMotorways": False,
        }

    def test_health_returns_status_and_security_headers(self):
        response = self.client.get("/health")
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json(), {"status": "ok"})
        self.assertEqual(response.headers["x-content-type-options"], "nosniff")

    def test_route_requires_api_key(self):
        response = self.client.post("/generate-route", json=self.request)
        self.assertEqual(response.status_code, 401)

    def test_route_rejects_invalid_api_key(self):
        response = self.client.post("/generate-route", json=self.request, headers={"X-API-Key": "wrong"})
        self.assertEqual(response.status_code, 403)

    def test_motorways_require_driving_profile(self):
        payload = {**self.request, "allowMotorways": True}
        with patch.object(main, "generate_custom_route") as generate:
            response = self.client.post("/generate-route", json=payload, headers={"X-API-Key": "ci-test-key"})
        self.assertEqual(response.status_code, 400)
        generate.assert_not_called()

    def test_route_maps_generator_result_to_response(self):
        result = {
            "route": [[-0.12, 51.5, 12.0], [-0.13, 51.51, 15.0]],
            "distance_m": 5100,
            "duration_s": 1800,
            "elevation_gain_m": 3,
            "elevation_loss_m": 1,
            "gpx_file_url": "/gpx/test.gpx",
            "gmaps_url": "https://www.google.com/maps/",
            "network_type": "car_motorway",
        }
        payload = {**self.request, "profile": "car", "allowMotorways": True}
        with patch.object(main, "generate_custom_route", return_value=result) as generate:
            response = self.client.post("/generate-route", json=payload, headers={"X-API-Key": "ci-test-key"})
        self.assertEqual(response.status_code, 200)
        self.assertEqual(response.json()["distance_m"], 5100)
        self.assertEqual(response.json()["gpx_file_url"], "/gpx/test.gpx")
        self.assertEqual(generate.call_args.kwargs["profile"], "car_motorway")


if __name__ == "__main__":
    unittest.main()
