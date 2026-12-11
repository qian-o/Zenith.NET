const prefersReducedMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;

function dot(a, b) {
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
}

function cross(a, b) {
    return [
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0]
    ];
}

function sub(a, b) {
    return [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
}

function normalizeVec(v) {
    const len = Math.hypot(v[0], v[1], v[2]) || 1;
    return [v[0] / len, v[1] / len, v[2] / len];
}

function fromAxisAngle(ax, ay, az, angle) {
    const len = Math.hypot(ax, ay, az);
    if (!len || !angle) return [0, 0, 0, 1];
    const half = angle * 0.5;
    const s = Math.sin(half) / len;
    return [ax * s, ay * s, az * s, Math.cos(half)];
}

function mulQuat(a, b) {
    const [ax, ay, az, aw] = a;
    const [bx, by, bz, bw] = b;
    return [
        aw * bx + ax * bw + ay * bz - az * by,
        aw * by - ax * bz + ay * bw + az * bx,
        aw * bz + ax * by - ay * bx + az * bw,
        aw * bw - ax * bx - ay * by - az * bz
    ];
}

function normalizeQuat(q) {
    const len = Math.hypot(q[0], q[1], q[2], q[3]) || 1;
    return [q[0] / len, q[1] / len, q[2] / len, q[3] / len];
}

function rotateVec(q, v) {
    const [qx, qy, qz, qw] = q;
    const [vx, vy, vz] = v;
    const tx = 2 * (qy * vz - qz * vy);
    const ty = 2 * (qz * vx - qx * vz);
    const tz = 2 * (qx * vy - qy * vx);
    return [
        vx + qw * tx + (qy * tz - qz * ty),
        vy + qw * ty + (qz * tx - qx * tz),
        vz + qw * tz + (qx * ty - qy * tx)
    ];
}

function orientFaceOutward(vertices, i, j, k) {
    const a = vertices[i];
    const b = vertices[j];
    const c = vertices[k];
    const normal = cross(sub(b, a), sub(c, a));
    const centroid = [a[0] + b[0] + c[0], a[1] + b[1] + c[1], a[2] + b[2] + c[2]];
    return dot(normal, centroid) >= 0 ? [i, j, k] : [i, k, j];
}

function createIcosahedron(radius) {
    const phi = (1 + Math.sqrt(5)) * 0.5;
    const scale = radius / Math.hypot(1, phi);
    const raw = [
        [0, -1, -phi], [0, -1, phi], [0, 1, -phi], [0, 1, phi],
        [-1, -phi, 0], [-1, phi, 0], [1, -phi, 0], [1, phi, 0],
        [-phi, 0, -1], [-phi, 0, 1], [phi, 0, -1], [phi, 0, 1]
    ];
    const vertices = raw.map(v => [v[0] * scale, v[1] * scale, v[2] * scale]);
    const edgeSet = new Set();
    const edges = [];
    const maxEdge = radius * 1.25;
    for (let i = 0; i < vertices.length; i++) {
        for (let j = i + 1; j < vertices.length; j++) {
            const d = Math.hypot(
                vertices[i][0] - vertices[j][0],
                vertices[i][1] - vertices[j][1],
                vertices[i][2] - vertices[j][2]
            );
            if (d < maxEdge) {
                edges.push([i, j]);
                edgeSet.add(`${i}:${j}`);
            }
        }
    }
    const faces = [];
    for (let i = 0; i < vertices.length; i++) {
        for (let j = i + 1; j < vertices.length; j++) {
            if (!edgeSet.has(`${i}:${j}`)) continue;
            for (let k = j + 1; k < vertices.length; k++) {
                if (edgeSet.has(`${j}:${k}`) && edgeSet.has(`${i}:${k}`)) {
                    faces.push(orientFaceOutward(vertices, i, j, k));
                }
            }
        }
    }
    return { vertices, edges, faces };
}

function createOctahedron(radius) {
    const vertices = [
        [radius, 0, 0], [-radius, 0, 0],
        [0, radius, 0], [0, -radius, 0],
        [0, 0, radius], [0, 0, -radius]
    ];
    const axes = [[0, 1], [2, 3], [4, 5]];
    const edgeSet = new Set();
    const edges = [];
    for (let i = 0; i < vertices.length; i++) {
        for (let j = i + 1; j < vertices.length; j++) {
            if (Math.abs(dot(vertices[i], vertices[j])) < 1e-6) {
                edges.push([i, j]);
                edgeSet.add(`${i}:${j}`);
            }
        }
    }
    const faces = [];
    for (let i = 0; i < vertices.length; i++) {
        for (let j = i + 1; j < vertices.length; j++) {
            if (!edgeSet.has(`${i}:${j}`)) continue;
            for (let k = j + 1; k < vertices.length; k++) {
                if (edgeSet.has(`${j}:${k}`) && edgeSet.has(`${i}:${k}`)) {
                    faces.push(orientFaceOutward(vertices, i, j, k));
                }
            }
        }
    }
    return { vertices, edges, faces, axes };
}

export function initializeHeroPolyhedron(canvas) {
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const outer = createIcosahedron(1);
    const inner = createOctahedron(0.46);
    const keyLight = normalizeVec([-0.45, -0.68, 0.58]);
    const camDist = 3.6;

    let q = normalizeQuat(mulQuat(
        fromAxisAngle(1, 0, 0, 0.42),
        mulQuat(fromAxisAngle(0, 1, 0, 0.58), fromAxisAngle(0, 0, 1, 0.16))
    ));
    let innerPhase = 0.52;
    let tiltX = 0;
    let tiltY = 0;
    let targetTiltX = 0;
    let targetTiltY = 0;

    let isDragging = false;
    let lastX = 0;
    let lastY = 0;
    let velX = 0;
    let velY = 0;

    let width = 0;
    let height = 0;
    let dpr = 1;
    let isDark = document.documentElement.getAttribute('data-theme') === 'dark';
    let isVisible = true;
    let rafId = 0;
    let lastTime = 0;

    const clamp = (value, min, max) => Math.max(min, Math.min(max, value));

    const projectAll = (vertices, quat, cx, cy, scale) => vertices.map(v => {
        const r = rotateVec(quat, v);
        const persp = camDist / (camDist - r[2]);
        return {
            x: r[0],
            y: r[1],
            z: r[2],
            sx: cx + r[0] * scale * persp,
            sy: cy + r[1] * scale * persp
        };
    });

    const draw = () => {
        if (!width || !height) return;
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        ctx.clearRect(0, 0, width, height);

        const cx = width * 0.5;
        const cy = height * 0.5;
        const scale = Math.min(width, height) * 0.395;

        const ink = isDark ? '237, 237, 237' : '23, 23, 23';
        const facetInk = isDark ? '255, 255, 255' : '23, 23, 23';
        const accent = isDark ? '50, 145, 255' : '0, 112, 243';

        const qView = normalizeQuat(mulQuat(
            fromAxisAngle(1, 0, 0, tiltX),
            mulQuat(fromAxisAngle(0, 1, 0, tiltY), q)
        ));
        const qInner = normalizeQuat(mulQuat(qView, fromAxisAngle(0.32, 0.89, 0.31, innerPhase)));

        const outerProj = projectAll(outer.vertices, qView, cx, cy, scale);
        const innerProj = projectAll(inner.vertices, qInner, cx, cy, scale);

        /* 1. Architectural equatorial reticle */
        const reticleR = scale * 1.15;
        ctx.save();
        ctx.beginPath();
        ctx.setLineDash([2, 5]);
        ctx.arc(cx, cy, reticleR, 0, Math.PI * 2);
        ctx.strokeStyle = `rgba(${ink}, ${isDark ? 0.11 : 0.085})`;
        ctx.lineWidth = 1;
        ctx.stroke();

        ctx.setLineDash([]);
        ctx.beginPath();
        const tick = 5;
        ctx.moveTo(cx - reticleR - tick, cy);
        ctx.lineTo(cx - reticleR + 1, cy);
        ctx.moveTo(cx + reticleR - 1, cy);
        ctx.lineTo(cx + reticleR + tick, cy);
        ctx.moveTo(cx, cy - reticleR - tick);
        ctx.lineTo(cx, cy - reticleR + 1);
        ctx.moveTo(cx, cy + reticleR - 1);
        ctx.lineTo(cx, cy + reticleR + tick);
        ctx.moveTo(cx - 3, cy);
        ctx.lineTo(cx + 3, cy);
        ctx.moveTo(cx, cy - 3);
        ctx.lineTo(cx, cy + 3);
        ctx.strokeStyle = `rgba(${ink}, ${isDark ? 0.15 : 0.12})`;
        ctx.lineWidth = 1;
        ctx.stroke();
        ctx.restore();

        /* Partition outer edges by depth */
        const outerBackEdges = [];
        const outerFrontEdges = [];
        for (const [i, j] of outer.edges) {
            const a = outerProj[i];
            const b = outerProj[j];
            const zMid = (a.z + b.z) * 0.5;
            if (zMid < 0) outerBackEdges.push({ a, b, zMid });
            else outerFrontEdges.push({ a, b, zMid });
        }
        outerBackEdges.sort((a, b) => a.zMid - b.zMid);
        outerFrontEdges.sort((a, b) => a.zMid - b.zMid);

        /* 2. Back-half outer edges */
        ctx.lineCap = 'round';
        ctx.lineJoin = 'round';
        ctx.lineWidth = 0.9;
        for (const edge of outerBackEdges) {
            const t = clamp(edge.zMid + 1, 0, 1);
            const alpha = 0.07 + t * 0.15;
            ctx.beginPath();
            ctx.moveTo(edge.a.sx, edge.a.sy);
            ctx.lineTo(edge.b.sx, edge.b.sy);
            ctx.strokeStyle = `rgba(${ink}, ${alpha.toFixed(3)})`;
            ctx.stroke();
        }

        /* 3. Inner electric-blue octahedron core */
        ctx.save();
        ctx.setLineDash([2, 3]);
        ctx.lineWidth = 0.75;
        ctx.strokeStyle = `rgba(${accent}, 0.22)`;
        for (const [i, j] of inner.axes) {
            const a = innerProj[i];
            const b = innerProj[j];
            ctx.beginPath();
            ctx.moveTo(a.sx, a.sy);
            ctx.lineTo(b.sx, b.sy);
            ctx.stroke();
        }
        ctx.restore();

        ctx.beginPath();
        ctx.arc(cx, cy, 1.8, 0, Math.PI * 2);
        ctx.fillStyle = `rgba(${accent}, 0.55)`;
        ctx.fill();

        const innerBackEdges = [];
        const innerFrontEdges = [];
        for (const [i, j] of inner.edges) {
            const a = innerProj[i];
            const b = innerProj[j];
            const zMid = (a.z + b.z) * 0.5;
            if (zMid < 0) innerBackEdges.push({ a, b, zMid });
            else innerFrontEdges.push({ a, b, zMid });
        }
        innerBackEdges.sort((a, b) => a.zMid - b.zMid);
        innerFrontEdges.sort((a, b) => a.zMid - b.zMid);

        ctx.lineWidth = 1;
        for (const edge of innerBackEdges) {
            const t = clamp((edge.zMid + 0.46) / 0.46, 0, 1);
            const alpha = 0.2 + t * 0.16;
            ctx.beginPath();
            ctx.moveTo(edge.a.sx, edge.a.sy);
            ctx.lineTo(edge.b.sx, edge.b.sy);
            ctx.strokeStyle = `rgba(${accent}, ${alpha.toFixed(3)})`;
            ctx.stroke();
        }

        const innerFaces = [];
        for (const [i, j, k] of inner.faces) {
            const a = innerProj[i];
            const b = innerProj[j];
            const c = innerProj[k];
            const n = normalizeVec(cross(
                [b.x - a.x, b.y - a.y, b.z - a.z],
                [c.x - a.x, c.y - a.y, c.z - a.z]
            ));
            const cx3 = (a.x + b.x + c.x) / 3;
            const cy3 = (a.y + b.y + c.y) / 3;
            const cz3 = (a.z + b.z + c.z) / 3;
            if (dot(n, [-cx3, -cy3, camDist - cz3]) > 0) {
                innerFaces.push({ a, b, c, zMid: cz3, light: Math.max(0, dot(n, keyLight)) });
            }
        }
        innerFaces.sort((a, b) => a.zMid - b.zMid);
        for (const face of innerFaces) {
            const alpha = (isDark ? 0.045 : 0.03) + (isDark ? 0.11 : 0.08) * face.light;
            ctx.beginPath();
            ctx.moveTo(face.a.sx, face.a.sy);
            ctx.lineTo(face.b.sx, face.b.sy);
            ctx.lineTo(face.c.sx, face.c.sy);
            ctx.closePath();
            ctx.fillStyle = `rgba(${accent}, ${alpha.toFixed(3)})`;
            ctx.fill();
        }

        ctx.lineWidth = 1.25;
        for (const edge of innerFrontEdges) {
            const t = clamp(edge.zMid / 0.46, 0, 1);
            const alpha = 0.52 + t * 0.42;
            ctx.beginPath();
            ctx.moveTo(edge.a.sx, edge.a.sy);
            ctx.lineTo(edge.b.sx, edge.b.sy);
            ctx.strokeStyle = `rgba(${accent}, ${alpha.toFixed(3)})`;
            ctx.stroke();
        }

        const sortedInnerVerts = [...innerProj].sort((a, b) => a.z - b.z);
        for (const v of sortedInnerVerts) {
            const alpha = clamp(0.45 + 0.5 * ((v.z + 0.46) / 0.92), 0.35, 0.95);
            ctx.beginPath();
            ctx.arc(v.sx, v.sy, 2.1, 0, Math.PI * 2);
            ctx.fillStyle = `rgba(${accent}, ${alpha.toFixed(3)})`;
            ctx.fill();
        }

        /* 4. Outer front-facing translucent architectural facets */
        const outerFaces = [];
        for (const [i, j, k] of outer.faces) {
            const a = outerProj[i];
            const b = outerProj[j];
            const c = outerProj[k];
            const n = normalizeVec(cross(
                [b.x - a.x, b.y - a.y, b.z - a.z],
                [c.x - a.x, c.y - a.y, c.z - a.z]
            ));
            const cx3 = (a.x + b.x + c.x) / 3;
            const cy3 = (a.y + b.y + c.y) / 3;
            const cz3 = (a.z + b.z + c.z) / 3;
            if (dot(n, [-cx3, -cy3, camDist - cz3]) > 0) {
                outerFaces.push({ a, b, c, zMid: cz3, light: Math.max(0, dot(n, keyLight)) });
            }
        }
        outerFaces.sort((a, b) => a.zMid - b.zMid);
        for (const face of outerFaces) {
            const alpha = (isDark ? 0.012 : 0.008) + (isDark ? 0.036 : 0.026) * face.light;
            ctx.beginPath();
            ctx.moveTo(face.a.sx, face.a.sy);
            ctx.lineTo(face.b.sx, face.b.sy);
            ctx.lineTo(face.c.sx, face.c.sy);
            ctx.closePath();
            ctx.fillStyle = `rgba(${facetInk}, ${alpha.toFixed(3)})`;
            ctx.fill();
        }

        /* 5. Front-half outer edges */
        ctx.lineWidth = 1.2;
        for (const edge of outerFrontEdges) {
            const t = clamp(edge.zMid, 0, 1);
            const alpha = 0.28 + t * 0.58;
            ctx.beginPath();
            ctx.moveTo(edge.a.sx, edge.a.sy);
            ctx.lineTo(edge.b.sx, edge.b.sy);
            ctx.strokeStyle = `rgba(${ink}, ${alpha.toFixed(3)})`;
            ctx.stroke();
        }

        /* 6. Outer vertices + precision CAD rings on nearest vertices */
        const sortedOuterVerts = [...outerProj].sort((a, b) => a.z - b.z);
        for (const v of sortedOuterVerts) {
            if (v.z < 0) {
                const alpha = 0.16 + clamp(v.z + 1, 0, 1) * 0.14;
                ctx.beginPath();
                ctx.arc(v.sx, v.sy, 1.5, 0, Math.PI * 2);
                ctx.fillStyle = `rgba(${ink}, ${alpha.toFixed(3)})`;
                ctx.fill();
            } else {
                const t = clamp(v.z, 0, 1);
                const alpha = 0.48 + t * 0.44;
                ctx.beginPath();
                ctx.arc(v.sx, v.sy, 2.2, 0, Math.PI * 2);
                ctx.fillStyle = `rgba(${ink}, ${alpha.toFixed(3)})`;
                ctx.fill();
                if (v.z > 0.58) {
                    ctx.beginPath();
                    ctx.arc(v.sx, v.sy, 4.5, 0, Math.PI * 2);
                    ctx.strokeStyle = `rgba(${ink}, 0.28)`;
                    ctx.lineWidth = 0.8;
                    ctx.stroke();
                }
            }
        }
    };

    const shouldAnimate = () => {
        if (document.hidden || !isVisible || !width || !height) return false;
        if (!prefersReducedMotion()) return true;
        return isDragging || Math.hypot(velX, velY) > 0.04
            || Math.abs(targetTiltX - tiltX) > 0.001
            || Math.abs(targetTiltY - tiltY) > 0.001;
    };

    const tick = now => {
        rafId = 0;
        const dt = lastTime ? Math.min(0.05, (now - lastTime) / 1000) : 0.016;
        lastTime = now;

        const damp = 1 - Math.exp(-8 * dt);
        tiltX += (targetTiltX - tiltX) * damp;
        tiltY += (targetTiltY - tiltY) * damp;

        if (!isDragging) {
            const speed = Math.hypot(velX, velY);
            if (speed > 0.04) {
                const step = speed * 0.0075 * (dt * 60);
                q = normalizeQuat(mulQuat(fromAxisAngle(-velY, velX, 0, step), q));
                const decay = Math.pow(0.93, dt * 60);
                velX *= decay;
                velY *= decay;
            } else {
                velX = 0;
                velY = 0;
            }
            if (!prefersReducedMotion()) {
                q = normalizeQuat(mulQuat(fromAxisAngle(0.22, 0.96, 0.17, 0.22 * dt), q));
                innerPhase -= 0.24 * dt;
            }
        }

        draw();
        if (shouldAnimate()) rafId = requestAnimationFrame(tick);
        else lastTime = 0;
    };

    const startLoop = () => {
        if (!rafId && shouldAnimate()) {
            lastTime = 0;
            rafId = requestAnimationFrame(tick);
        }
    };

    const stopLoop = () => {
        if (rafId) {
            cancelAnimationFrame(rafId);
            rafId = 0;
            lastTime = 0;
        }
    };

    const resize = () => {
        const container = canvas.parentElement || canvas;
        const rect = container.getBoundingClientRect();
        width = rect.width;
        height = rect.height;
        dpr = Math.min(window.devicePixelRatio || 1, 2.5);
        if (!width || !height) {
            stopLoop();
            return;
        }
        canvas.width = Math.round(width * dpr);
        canvas.height = Math.round(height * dpr);
        draw();
        startLoop();
    };

    const hero = canvas.closest('.geist-hero') || canvas;
    hero.addEventListener('pointermove', event => {
        if (isDragging || event.pointerType !== 'mouse' || prefersReducedMotion()) return;
        const rect = hero.getBoundingClientRect();
        if (!rect.width || !rect.height) return;
        const nx = (event.clientX - rect.left) / rect.width - 0.5;
        const ny = (event.clientY - rect.top) / rect.height - 0.5;
        targetTiltY = clamp(nx, -0.5, 0.5) * 0.16;
        targetTiltX = -clamp(ny, -0.5, 0.5) * 0.14;
        startLoop();
    }, { passive: true });
    hero.addEventListener('pointerleave', () => {
        targetTiltX = 0;
        targetTiltY = 0;
        startLoop();
    });

    canvas.addEventListener('pointerdown', event => {
        if (event.button !== 0 && event.pointerType === 'mouse') return;
        isDragging = true;
        lastX = event.clientX;
        lastY = event.clientY;
        velX = 0;
        velY = 0;
        canvas.classList.add('is-dragging');
        try { canvas.setPointerCapture(event.pointerId); } catch { /* Capture optional. */ }
        startLoop();
    });

    canvas.addEventListener('pointermove', event => {
        if (!isDragging) return;
        const dx = event.clientX - lastX;
        const dy = event.clientY - lastY;
        lastX = event.clientX;
        lastY = event.clientY;
        const dist = Math.hypot(dx, dy);
        if (dist > 0) {
            q = normalizeQuat(mulQuat(fromAxisAngle(-dy, dx, 0, dist * 0.0075), q));
            velX = velX * 0.5 + dx * 0.5;
            velY = velY * 0.5 + dy * 0.5;
            draw();
        }
    });

    const endDrag = event => {
        if (!isDragging) return;
        isDragging = false;
        canvas.classList.remove('is-dragging');
        if (event?.pointerId !== undefined) {
            try { canvas.releasePointerCapture(event.pointerId); } catch { /* Ignore release error. */ }
        }
        startLoop();
    };
    canvas.addEventListener('pointerup', endDrag);
    canvas.addEventListener('pointercancel', endDrag);

    if ('ResizeObserver' in window) {
        const ro = new ResizeObserver(resize);
        ro.observe(canvas.parentElement || canvas);
    } else {
        window.addEventListener('resize', resize, { passive: true });
    }

    if ('IntersectionObserver' in window) {
        const io = new IntersectionObserver(entries => {
            isVisible = entries.some(entry => entry.isIntersecting);
            if (isVisible) startLoop();
            else stopLoop();
        }, { threshold: 0.01 });
        io.observe(canvas);
    }

    document.addEventListener('visibilitychange', () => {
        if (document.hidden) stopLoop();
        else startLoop();
    });

    new MutationObserver(() => {
        isDark = document.documentElement.getAttribute('data-theme') === 'dark';
        draw();
    }).observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });

    window.matchMedia('(prefers-reduced-motion: reduce)').addEventListener('change', () => {
        if (prefersReducedMotion()) {
            stopLoop();
            draw();
        } else {
            startLoop();
        }
    });

    resize();
}
