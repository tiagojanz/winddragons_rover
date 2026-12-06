#include "no_go_zones.h"
#include <cassert>
#include <cstdio>
#include <cstring>

static NoGoZone makeMolheZone(bool activeNow) {
  NoGoZone z;
  std::memset(&z, 0, sizeof(z));
  z.id = 2;
  std::strncpy(z.name, "Molhe", sizeof(z.name) - 1);
  z.is_tidal = true;
  z.active_now = activeNow;
  z.min_safe_tide_m = 2.0f;
  z.buffer_m = 8.0f;

  // Real 11-vertex Molhe polygon created on Spot #7 (Praia da Velha - Seixal)
  const double pts[11][2] = {
      {38.645492, -9.092184}, {38.645798, -9.092732}, {38.646292, -9.092318},
      {38.645924, -9.091696}, {38.645626, -9.091315}, {38.645568, -9.091047},
      {38.645413, -9.091176}, {38.645387, -9.091294}, {38.645413, -9.091455},
      {38.645425, -9.091624}, {38.645381, -9.091761}};
  z.vertex_count = 11;
  for (uint8_t i = 0; i < 11; ++i) {
    z.vertices[i] = {pts[i][0], pts[i][1]};
  }
  return z;
}

int main() {
  using namespace NoGoNav;

  // 1. Low tide: Molhe is active
  NoGoZone molheLow = makeMolheZone(true);
  GeoPoint inflated[MAX_NO_GO_VERTICES];
  uint8_t infCount =
      inflatePolygon(molheLow.vertices, molheLow.vertex_count, molheLow.buffer_m,
                     inflated);
  assert(infCount == 11);

  // Target inside Molhe must be blocked
  SafeRoutePlan blockedPlan;
  GeoPoint outsideNorth = {38.646800, -9.092000};
  GeoPoint insideMolhe = {38.645800, -9.092100};
  bool okBlocked =
      planSafeRoute(outsideNorth, insideMolhe, &molheLow, 1, blockedPlan);
  assert(!okBlocked);
  assert(!blockedPlan.safe);
  assert(blockedPlan.target_blocked);
  assert(std::strcmp(blockedPlan.blocked_zone_name, "Molhe") == 0);

  // Crossing from SW side to NE side across Molhe must compute safe contour
  // detour
  SafeRoutePlan detourPlan;
  GeoPoint southSide = {38.645050, -9.092400};
  GeoPoint northSide = {38.646550, -9.091500};
  bool okDetour =
      planSafeRoute(southSide, northSide, &molheLow, 1, detourPlan);
  assert(okDetour);
  assert(detourPlan.safe);
  assert(!detourPlan.target_blocked);
  assert(detourPlan.detour);
  assert(detourPlan.waypoint_count >= 2);
  assert(detourPlan.total_dist_m >= detourPlan.direct_dist_m);

  // Verify every leg of the detour path clears the 8m-inflated Molhe polygon
  GeoPoint prev = southSide;
  for (uint8_t i = 0; i < detourPlan.waypoint_count; ++i) {
    assert(!segmentIntersectsPolygon(prev, detourPlan.waypoints[i], inflated,
                                     infCount));
    prev = detourPlan.waypoints[i];
  }
  assert(haversineMeters(detourPlan.waypoints[detourPlan.waypoint_count - 1],
                         northSide) < 0.5);

  // 2. High tide: Molhe is navigable -> direct 1-waypoint route
  NoGoZone molheHigh = makeMolheZone(false);
  SafeRoutePlan directPlan;
  bool okDirect =
      planSafeRoute(southSide, northSide, &molheHigh, 1, directPlan);
  assert(okDirect);
  assert(directPlan.safe);
  assert(!directPlan.detour);
  assert(directPlan.waypoint_count == 1);

  std::printf("[OK] C++ No-Go Zones & Safe Contour Router passed (detour=%u "
              "waypoints, %um vs %um direct)!\n",
              (unsigned)detourPlan.waypoint_count,
              (unsigned)detourPlan.total_dist_m,
              (unsigned)detourPlan.direct_dist_m);
  return 0;
}
