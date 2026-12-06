#pragma once

#include <algorithm>
#include <math.h>
#include <stdint.h>
#include <string.h>
#include <vector>

#ifndef MAX_NO_GO_ZONES
#define MAX_NO_GO_ZONES 8
#endif

#ifndef MAX_NO_GO_VERTICES
#define MAX_NO_GO_VERTICES 16
#endif

#ifndef MAX_ROUTE_WAYPOINTS
#define MAX_ROUTE_WAYPOINTS 8
#endif

#ifndef SAFE_ROUTE_CAPTURE_RADIUS_M
#define SAFE_ROUTE_CAPTURE_RADIUS_M 12.0f
#endif

struct GeoPoint {
  double lat;
  double lng;
};

struct NoGoZone {
  uint16_t id;
  char name[32];
  bool is_tidal;
  bool active_now;
  float min_safe_tide_m;
  float buffer_m;
  uint8_t vertex_count;
  GeoPoint vertices[MAX_NO_GO_VERTICES];
};

struct TideSummary {
  bool valid;
  float height_m;
  float height_30m_m;
  float min_30m_m;
  char status[16];
  char next_extreme_type[16];
  char next_extreme_time[8];
  float next_extreme_m;
  uint32_t updated_ms;
};

struct SafeRoutePlan {
  bool safe;
  bool target_blocked;
  bool start_blocked;
  bool detour;
  char blocked_zone_name[32];
  uint8_t waypoint_count;
  GeoPoint waypoints[MAX_ROUTE_WAYPOINTS];
  uint32_t direct_dist_m;
  uint32_t total_dist_m;
};

namespace NoGoNav {

static constexpr double kMetersPerDegLat = 111320.0;
static constexpr double kDegToRad = 0.01745329251994329577;
static constexpr double kEps = 1e-9;

struct XYPoint {
  double x;
  double y;
};

inline double haversineMeters(const GeoPoint &a, const GeoPoint &b) {
  const double R = 6371000.0;
  double dLat = (b.lat - a.lat) * kDegToRad;
  double dLng = (b.lng - a.lng) * kDegToRad;
  double lat1 = a.lat * kDegToRad;
  double lat2 = b.lat * kDegToRad;
  double sLat = sin(dLat * 0.5);
  double sLng = sin(dLng * 0.5);
  double s = sLat * sLat + cos(lat1) * cos(lat2) * sLng * sLng;
  if (s > 1.0)
    s = 1.0;
  if (s < 0.0)
    s = 0.0;
  return R * 2.0 * atan2(sqrt(s), sqrt(1.0 - s));
}

inline GeoPoint getCentroid(const GeoPoint *poly, uint8_t n) {
  if (!poly || n == 0)
    return {0.0, 0.0};
  double sLat = 0.0;
  double sLng = 0.0;
  for (uint8_t i = 0; i < n; ++i) {
    sLat += poly[i].lat;
    sLng += poly[i].lng;
  }
  return {sLat / n, sLng / n};
}

inline double metersPerDegLng(double refLat) {
  double c = cos(refLat * kDegToRad);
  if (c < 0.0)
    c = -c;
  if (c < 0.05)
    c = 0.05;
  return kMetersPerDegLat * c;
}

inline XYPoint toLocalXY(const GeoPoint &pt, const GeoPoint &ref) {
  return {
      (pt.lng - ref.lng) * metersPerDegLng(ref.lat),
      (pt.lat - ref.lat) * kMetersPerDegLat};
}

inline GeoPoint fromLocalXY(double x, double y, const GeoPoint &ref) {
  return {
      ref.lat + (y / kMetersPerDegLat),
      ref.lng + (x / metersPerDegLng(ref.lat))};
}

inline bool pointOnSegmentXY(const XYPoint &p, const XYPoint &a,
                             const XYPoint &b, double tolM = 0.05) {
  double dx = b.x - a.x;
  double dy = b.y - a.y;
  double lenSq = dx * dx + dy * dy;
  if (lenSq <= kEps) {
    return hypot(p.x - a.x, p.y - a.y) <= tolM;
  }
  double t = ((p.x - a.x) * dx + (p.y - a.y) * dy) / lenSq;
  if (t < 0.0)
    t = 0.0;
  if (t > 1.0)
    t = 1.0;
  double px = a.x + t * dx;
  double py = a.y + t * dy;
  return hypot(p.x - px, p.y - py) <= tolM;
}

inline bool isPointInPolygon(const GeoPoint &pt, const GeoPoint *poly,
                             uint8_t n) {
  if (!poly || n < 3)
    return false;
  GeoPoint ref = getCentroid(poly, n);
  XYPoint p = toLocalXY(pt, ref);

  XYPoint verts[MAX_NO_GO_VERTICES];
  uint8_t count = (n > MAX_NO_GO_VERTICES) ? MAX_NO_GO_VERTICES : n;
  for (uint8_t i = 0; i < count; ++i) {
    verts[i] = toLocalXY(poly[i], ref);
  }

  bool inside = false;
  for (uint8_t i = 0, j = count - 1; i < count; j = i++) {
    const XYPoint &a = verts[j];
    const XYPoint &b = verts[i];
    if (pointOnSegmentXY(p, a, b))
      return true;
    bool cross = ((a.y > p.y) != (b.y > p.y)) &&
                 (p.x < ((b.x - a.x) * (p.y - a.y)) / (b.y - a.y) + a.x);
    if (cross)
      inside = !inside;
  }
  return inside;
}

inline double orient2D(const XYPoint &a, const XYPoint &b, const XYPoint &c) {
  return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
}

inline bool onBBoxXY(const XYPoint &a, const XYPoint &b, const XYPoint &p) {
  double minX = (a.x < b.x) ? a.x : b.x;
  double maxX = (a.x > b.x) ? a.x : b.x;
  double minY = (a.y < b.y) ? a.y : b.y;
  double maxY = (a.y > b.y) ? a.y : b.y;
  return p.x >= minX - kEps && p.x <= maxX + kEps && p.y >= minY - kEps &&
         p.y <= maxY + kEps;
}

inline bool segmentsIntersectXY(const XYPoint &a1, const XYPoint &a2,
                                const XYPoint &b1, const XYPoint &b2) {
  double o1 = orient2D(a1, a2, b1);
  double o2 = orient2D(a1, a2, b2);
  double o3 = orient2D(b1, b2, a1);
  double o4 = orient2D(b1, b2, a2);

  if (((o1 > kEps && o2 < -kEps) || (o1 < -kEps && o2 > kEps)) &&
      ((o3 > kEps && o4 < -kEps) || (o3 < -kEps && o4 > kEps))) {
    return true;
  }
  if (fabs(o1) <= kEps && onBBoxXY(a1, a2, b1))
    return true;
  if (fabs(o2) <= kEps && onBBoxXY(a1, a2, b2))
    return true;
  if (fabs(o3) <= kEps && onBBoxXY(b1, b2, a1))
    return true;
  if (fabs(o4) <= kEps && onBBoxXY(b1, b2, a2))
    return true;
  return false;
}

inline bool segmentIntersectsPolygon(const GeoPoint &p1, const GeoPoint &p2,
                                     const GeoPoint *poly, uint8_t n) {
  if (!poly || n < 3)
    return false;
  if (isPointInPolygon(p1, poly, n) || isPointInPolygon(p2, poly, n))
    return true;
  GeoPoint mid = {(p1.lat + p2.lat) * 0.5, (p1.lng + p2.lng) * 0.5};
  if (isPointInPolygon(mid, poly, n))
    return true;

  GeoPoint ref = getCentroid(poly, n);
  XYPoint a = toLocalXY(p1, ref);
  XYPoint b = toLocalXY(p2, ref);

  XYPoint verts[MAX_NO_GO_VERTICES];
  uint8_t count = (n > MAX_NO_GO_VERTICES) ? MAX_NO_GO_VERTICES : n;
  for (uint8_t i = 0; i < count; ++i) {
    verts[i] = toLocalXY(poly[i], ref);
  }

  for (uint8_t i = 0; i < count; ++i) {
    const XYPoint &v1 = verts[i];
    const XYPoint &v2 = verts[(i + 1) % count];
    if (segmentsIntersectXY(a, b, v1, v2))
      return true;
  }
  return false;
}

inline uint8_t inflatePolygon(const GeoPoint *src, uint8_t n, float bufferM,
                              GeoPoint *dst) {
  if (!src || !dst || n < 3)
    return 0;
  uint8_t count = (n > MAX_NO_GO_VERTICES) ? MAX_NO_GO_VERTICES : n;
  if (bufferM <= 0.0f) {
    for (uint8_t i = 0; i < count; ++i)
      dst[i] = src[i];
    return count;
  }

  GeoPoint ref = getCentroid(src, count);
  XYPoint verts[MAX_NO_GO_VERTICES];
  for (uint8_t i = 0; i < count; ++i) {
    verts[i] = toLocalXY(src[i], ref);
  }

  double signedArea = 0.0;
  for (uint8_t i = 0; i < count; ++i) {
    uint8_t nxt = (i + 1) % count;
    signedArea += verts[i].x * verts[nxt].y - verts[nxt].x * verts[i].y;
  }
  double sign = (signedArea >= 0.0) ? 1.0 : -1.0;

  XYPoint normals[MAX_NO_GO_VERTICES];
  for (uint8_t i = 0; i < count; ++i) {
    uint8_t nxt = (i + 1) % count;
    double dx = verts[nxt].x - verts[i].x;
    double dy = verts[nxt].y - verts[i].y;
    double len = hypot(dx, dy);
    if (len <= kEps) {
      normals[i] = {0.0, 0.0};
    } else {
      normals[i] = {(sign * dy) / len, (-sign * dx) / len};
    }
  }

  for (uint8_t i = 0; i < count; ++i) {
    const XYPoint &nPrev = normals[(i + count - 1) % count];
    const XYPoint &nCurr = normals[i];
    double bx = nPrev.x + nCurr.x;
    double by = nPrev.y + nCurr.y;
    double bLen = hypot(bx, by);
    double ox = 0.0;
    double oy = 0.0;
    if (bLen < 0.05) {
      ox = nCurr.x * bufferM;
      oy = nCurr.y * bufferM;
    } else {
      double dot = nPrev.x * nCurr.x + nPrev.y * nCurr.y;
      if (dot < -0.99)
        dot = -0.99;
      if (dot > 1.0)
        dot = 1.0;
      double denom = 1.0 + dot;
      if (denom < 0.16)
        denom = 0.16;
      double factor = sqrt(2.0 / denom);
      if (factor < 1.0)
        factor = 1.0;
      if (factor > 2.5)
        factor = 2.5;
      ox = (bx / bLen) * bufferM * factor;
      oy = (by / bLen) * bufferM * factor;
    }
    dst[i] = fromLocalXY(verts[i].x + ox, verts[i].y + oy, ref);
  }
  return count;
}

inline bool planSafeRoute(const GeoPoint &from, const GeoPoint &to,
                          const NoGoZone *zones, uint8_t zoneCount,
                          SafeRoutePlan &out) {
  memset(&out, 0, sizeof(out));
  double directM = haversineMeters(from, to);
  out.direct_dist_m = (uint32_t)llround(directM);

  struct ActiveObs {
    uint8_t zoneIdx;
    uint8_t count;
    GeoPoint blockPoly[MAX_NO_GO_VERTICES];
    GeoPoint graphPoly[MAX_NO_GO_VERTICES];
  };

  std::vector<ActiveObs> obs;
  for (uint8_t i = 0; i < zoneCount && zones != nullptr; ++i) {
    if (!zones[i].active_now || zones[i].vertex_count < 3)
      continue;
    ActiveObs item;
    item.zoneIdx = i;
    float buf = zones[i].buffer_m > 0.0f ? zones[i].buffer_m : 0.0f;
    item.count =
        inflatePolygon(zones[i].vertices, zones[i].vertex_count, buf,
                       item.blockPoly);
    inflatePolygon(zones[i].vertices, zones[i].vertex_count, buf + 2.5f,
                   item.graphPoly);
    if (item.count >= 3) {
      obs.push_back(item);
    }
  }

  if (obs.empty()) {
    out.safe = true;
    out.waypoint_count = 1;
    out.waypoints[0] = to;
    out.total_dist_m = out.direct_dist_m;
    return true;
  }

  // 1. Check if destination is inside any active hazard
  for (const auto &o : obs) {
    if (isPointInPolygon(to, o.blockPoly, o.count)) {
      out.safe = false;
      out.target_blocked = true;
      strncpy(out.blocked_zone_name, zones[o.zoneIdx].name,
              sizeof(out.blocked_zone_name) - 1);
      return false;
    }
  }

  // 2. Check if direct segment is already completely clear
  bool directCrosses = false;
  for (const auto &o : obs) {
    if (segmentIntersectsPolygon(from, to, o.blockPoly, o.count)) {
      directCrosses = true;
      break;
    }
  }
  if (!directCrosses) {
    out.safe = true;
    out.waypoint_count = 1;
    out.waypoints[0] = to;
    out.total_dist_m = out.direct_dist_m;
    return true;
  }

  // 3. Check if start position itself is trapped inside an obstacle
  for (const auto &o : obs) {
    if (isPointInPolygon(from, o.blockPoly, o.count)) {
      out.safe = false;
      out.start_blocked = true;
      strncpy(out.blocked_zone_name, zones[o.zoneIdx].name,
              sizeof(out.blocked_zone_name) - 1);
      return false;
    }
  }

  // 4. Visibility graph + Dijkstra with on-the-fly edge checks (low RAM)
  std::vector<GeoPoint> nodes;
  nodes.reserve(96);
  nodes.push_back(from); // index 0 = start
  nodes.push_back(to);   // index 1 = target

  for (const auto &o : obs) {
    for (uint8_t v = 0; v < o.count; ++v) {
      if (nodes.size() >= 96)
        break;
      const GeoPoint &cand = o.graphPoly[v];
      bool insideAny = false;
      for (const auto &other : obs) {
        if (isPointInPolygon(cand, other.blockPoly, other.count)) {
          insideAny = true;
          break;
        }
      }
      if (!insideAny) {
        nodes.push_back(cand);
      }
    }
    if (nodes.size() >= 96)
      break;
  }

  size_t n = nodes.size();
  std::vector<float> dist(n, 1e12f);
  std::vector<int16_t> prev(n, -1);
  std::vector<uint8_t> visited(n, 0);
  dist[0] = 0.0f;

  for (size_t step = 0; step < n; ++step) {
    int u = -1;
    float best = 1e11f;
    for (size_t i = 0; i < n; ++i) {
      if (!visited[i] && dist[i] < best) {
        best = dist[i];
        u = (int)i;
      }
    }
    if (u < 0 || u == 1)
      break;
    visited[u] = 1;

    for (size_t v = 0; v < n; ++v) {
      if (visited[v] || (int)v == u)
        continue;
      float w = (float)haversineMeters(nodes[u], nodes[v]);
      if (dist[u] + w >= dist[v])
        continue;
      bool blocked = false;
      for (const auto &o : obs) {
        if (segmentIntersectsPolygon(nodes[u], nodes[v], o.blockPoly, o.count)) {
          blocked = true;
          break;
        }
      }
      if (!blocked) {
        dist[v] = dist[u] + w;
        prev[v] = (int16_t)u;
      }
    }
  }

  if (dist[1] >= 1e11f) {
    out.safe = false;
    return false;
  }

  std::vector<uint16_t> revPath;
  for (int cur = 1; cur != -1; cur = prev[cur]) {
    revPath.push_back((uint16_t)cur);
  }
  std::reverse(revPath.begin(), revPath.end());

  // Skip node 0 (from); store sequential targets ending at `to`
  uint8_t wpCount = 0;
  for (size_t i = 1; i < revPath.size(); ++i) {
    if (wpCount < MAX_ROUTE_WAYPOINTS - 1 || i == revPath.size() - 1) {
      out.waypoints[wpCount++] = nodes[revPath[i]];
      if (wpCount >= MAX_ROUTE_WAYPOINTS)
        break;
    }
  }
  if (wpCount > 0) {
    out.waypoints[wpCount - 1] = to;
  }

  out.safe = true;
  out.detour = (revPath.size() > 2);
  out.waypoint_count = wpCount;
  out.total_dist_m = (uint32_t)llround(dist[1]);
  return true;
}

} // namespace NoGoNav
