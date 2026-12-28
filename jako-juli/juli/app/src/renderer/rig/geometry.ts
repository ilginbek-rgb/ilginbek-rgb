/**
 * Geometry builders for the placeholder parrot. All sizes in bird units (1 = body length).
 */
import {
  BufferGeometry,
  CapsuleGeometry,
  ConeGeometry,
  Float32BufferAttribute,
  LatheGeometry,
  Shape,
  ShapeGeometry,
  SphereGeometry,
  Vector2,
  Vector3,
} from 'three';

/** Solid of revolution around the local x axis from (x, radius) control points. */
export function latheAlongX(profile: Array<[number, number]>, radialSegments = 20): BufferGeometry {
  const pts: Vector2[] = [];
  // Densify with Catmull-Rom so few control points give a smooth outline.
  const n = profile.length;
  const at = (i: number): [number, number] => profile[Math.min(n - 1, Math.max(0, i))] as [number, number];
  const steps = 5;
  for (let i = 0; i < n - 1; i++) {
    const p0 = at(i - 1);
    const p1 = at(i);
    const p2 = at(i + 1);
    const p3 = at(i + 2);
    for (let s = 0; s < steps; s++) {
      const t = s / steps;
      const t2 = t * t;
      const t3 = t2 * t;
      const cr = (a: number, b: number, c: number, d: number): number =>
        0.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (-a + 3 * b - 3 * c + d) * t3);
      pts.push(new Vector2(Math.max(0, cr(p0[1], p1[1], p2[1], p3[1])), cr(p0[0], p1[0], p2[0], p3[0])));
    }
  }
  const last = at(n - 1);
  pts.push(new Vector2(Math.max(0, last[1]), last[0]));
  const g = new LatheGeometry(pts, radialSegments);
  // Lathe spins around y; lay the axis along +x.
  g.rotateZ(-Math.PI / 2);
  g.computeVertexNormals();
  return g;
}

export function ellipsoid(rx: number, ry: number, rz: number, segments = 14): BufferGeometry {
  const g = new SphereGeometry(1, segments, Math.max(8, Math.round(segments * 0.7)));
  g.scale(rx, ry, rz);
  return g;
}

/**
 * Tube with elliptical cross-section swept along a path in the local xy plane (used for the
 * hooked beak). `half[i]` = [half height in the plane, half width along z] at path point i.
 */
export function taperedTube(path: Vector3[], half: Array<[number, number]>, radial = 10): BufferGeometry {
  const positions: number[] = [];
  const indices: number[] = [];
  const n = path.length;
  for (let i = 0; i < n; i++) {
    const p = path[i] as Vector3;
    const prev = path[Math.max(0, i - 1)] as Vector3;
    const next = path[Math.min(n - 1, i + 1)] as Vector3;
    const tx = next.x - prev.x;
    const ty = next.y - prev.y;
    const tl = Math.hypot(tx, ty) || 1;
    // In-plane normal of the path.
    const nx = -ty / tl;
    const ny = tx / tl;
    const h = half[i] as [number, number];
    for (let k = 0; k < radial; k++) {
      const a = (k / radial) * Math.PI * 2;
      const c = Math.cos(a) * h[0];
      const s = Math.sin(a) * h[1];
      positions.push(p.x + nx * c, p.y + ny * c, p.z + s);
    }
  }
  for (let i = 0; i < n - 1; i++) {
    for (let k = 0; k < radial; k++) {
      const a = i * radial + k;
      const b = i * radial + ((k + 1) % radial);
      const c = (i + 1) * radial + k;
      const d = (i + 1) * radial + ((k + 1) % radial);
      indices.push(a, b, c, b, d, c);
    }
  }
  // Close both ends with fans.
  const first = path[0] as Vector3;
  const lastP = path[n - 1] as Vector3;
  const iFirst = positions.length / 3;
  positions.push(first.x, first.y, first.z);
  const iLast = iFirst + 1;
  positions.push(lastP.x, lastP.y, lastP.z);
  for (let k = 0; k < radial; k++) {
    const k1 = (k + 1) % radial;
    indices.push(iFirst, k1, k);
    indices.push(iLast, (n - 1) * radial + k, (n - 1) * radial + k1);
  }
  const g = new BufferGeometry();
  g.setAttribute('position', new Float32BufferAttribute(positions, 3));
  g.setIndex(indices);
  g.computeVertexNormals();
  return g;
}

/** Sample a cubic Bezier in the xy plane. */
export function bezierXY(p: [number, number][], samples: number): Vector3[] {
  const [a, b, c, d] = p as [[number, number], [number, number], [number, number], [number, number]];
  const out: Vector3[] = [];
  for (let i = 0; i <= samples; i++) {
    const t = i / samples;
    const u = 1 - t;
    const w0 = u * u * u;
    const w1 = 3 * u * u * t;
    const w2 = 3 * u * t * t;
    const w3 = t * t * t;
    out.push(
      new Vector3(
        w0 * a[0] + w1 * b[0] + w2 * c[0] + w3 * d[0],
        w0 * a[1] + w1 * b[1] + w2 * c[1] + w3 * d[1],
        0,
      ),
    );
  }
  return out;
}

/**
 * Flat feather in the local xz plane: quill at the origin, tip at +z. `from`/`to` (0..1 of the
 * length) cut out a section so a tail feather can have a separately coloured tip.
 */
export function featherPlane(length: number, width: number, from = 0, to = 1): BufferGeometry {
  const half = width / 2;
  const widthAt = (t: number): number => {
    // Narrow quill, full width over most of the vane, rounded tip.
    const rootTaper = Math.min(1, 0.45 + t / 0.25);
    const tip = t > 0.82 ? Math.sqrt(Math.max(0, 1 - ((t - 0.82) / 0.18) ** 2)) : 1;
    return half * rootTaper * tip;
  };
  const steps = 10;
  const shape = new Shape();
  for (let i = 0; i <= steps; i++) {
    const t = from + ((to - from) * i) / steps;
    const x = widthAt(t);
    if (i === 0) shape.moveTo(x, t * length);
    else shape.lineTo(x, t * length);
  }
  for (let i = steps; i >= 0; i--) {
    const t = from + ((to - from) * i) / steps;
    shape.lineTo(-widthAt(t), t * length);
  }
  const g = new ShapeGeometry(shape);
  // Shape lives in xy; lay it into xz with the tip at +z.
  g.rotateX(Math.PI / 2);
  g.computeVertexNormals();
  return g;
}

/** Capsule along +x starting at the origin. */
export function capsuleAlongX(radius: number, length: number): BufferGeometry {
  const g = new CapsuleGeometry(radius, Math.max(1e-4, length), 3, 8);
  g.rotateZ(-Math.PI / 2);
  g.translate(length / 2, 0, 0);
  return g;
}

/** Capsule along -y starting at the origin (leg segments hang from their joint). */
export function capsuleDown(radiusTop: number, radiusBottom: number, length: number): BufferGeometry {
  const r = Math.max(radiusTop, radiusBottom);
  const g = new CapsuleGeometry(r, Math.max(1e-4, length), 3, 8);
  g.translate(0, -length / 2, 0);
  if (radiusTop !== radiusBottom) {
    // Taper by scaling x/z linearly with y.
    const pos = g.getAttribute('position');
    for (let i = 0; i < pos.count; i++) {
      const t = Math.min(1, Math.max(0, -pos.getY(i) / length));
      const k = (radiusTop + (radiusBottom - radiusTop) * t) / r;
      pos.setX(i, pos.getX(i) * k);
      pos.setZ(i, pos.getZ(i) * k);
    }
    g.computeVertexNormals();
  }
  return g;
}

/** Claw: small curved-looking cone pointing along +x and slightly down. */
export function clawGeometry(radius: number, length: number): BufferGeometry {
  const g = new ConeGeometry(radius, length, 6);
  g.rotateZ(-Math.PI / 2);
  g.translate(length / 2, 0, 0);
  g.rotateZ(-0.5);
  return g;
}
