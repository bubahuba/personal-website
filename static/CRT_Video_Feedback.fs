/*{
	"DESCRIPTION": "Analog CRT video feedback matching the web emulator (feedback.rgb.sk). Square ping-pong loop — zoom, tilt, pan, decay, chromatic split, hue drift — then display-only view color. Default view: full color. No input image; generator.",
	"CREDIT": "https://feedback.rgb.sk",
	"ISFVSN": "2.0",
	"CATEGORIES": [
		"Generator",
		"Film",
		"Stylize"
	],
	"INPUTS": [
		{
			"NAME": "zoom",
			"LABEL": "Zoom",
			"TYPE": "float",
			"MIN": 0.5,
			"MAX": 2.0,
			"DEFAULT": 0.991892
		},
		{
			"NAME": "tilt",
			"LABEL": "Tilt",
			"TYPE": "float",
			"MIN": -180.0,
			"MAX": 180.0,
			"DEFAULT": -26.07
		},
		{
			"NAME": "panX",
			"LABEL": "Pan X",
			"TYPE": "float",
			"MIN": -0.5,
			"MAX": 0.5,
			"DEFAULT": 0.0
		},
		{
			"NAME": "panY",
			"LABEL": "Pan Y",
			"TYPE": "float",
			"MIN": -0.5,
			"MAX": 0.5,
			"DEFAULT": 0.0
		},
		{
			"NAME": "colorMode",
			"LABEL": "View",
			"TYPE": "long",
			"VALUES": [0, 1, 2, 3, 4, 5, 6, 7],
			"LABELS": [
				"Color",
				"Red",
				"Green",
				"Blue",
				"Invert Color",
				"Invert Red",
				"Invert Green",
				"Invert Blue"
			],
			"DEFAULT": 0
		},
		{
			"NAME": "decay",
			"LABEL": "Decay",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 1.0,
			"DEFAULT": 0.9
		},
		{
			"NAME": "contrast",
			"LABEL": "Contrast",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 3.0,
			"DEFAULT": 1.32
		},
		{
			"NAME": "gain",
			"LABEL": "Gain",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 2.0,
			"DEFAULT": 0.33
		},
		{
			"NAME": "hueRate",
			"LABEL": "Hue Rate",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 0.02,
			"DEFAULT": 0.0018
		},
		{
			"NAME": "rgbSplit",
			"LABEL": "RGB Split",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 0.05,
			"DEFAULT": 0.004
		},
		{
			"NAME": "phosphorSplit",
			"LABEL": "Phosphor Split",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 0.01,
			"DEFAULT": 0.00095
		},
		{
			"NAME": "noise",
			"LABEL": "Noise",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 0.2,
			"DEFAULT": 0.028
		},
		{
			"NAME": "clearLoop",
			"LABEL": "Clear Loop",
			"TYPE": "float",
			"MIN": 0.0,
			"MAX": 1.0,
			"DEFAULT": 0.0
		}
	],
	"PASSES": [
		{
			"TARGET": "loopState",
			"PERSISTENT": true,
			"FLOAT": true,
			"WIDTH": "1.0",
			"HEIGHT": "1.0"
		},
		{
			"TARGET": "feedbackBuffer",
			"PERSISTENT": true,
			"FLOAT": true,
			"WIDTH": "floor(max(min(min($WIDTH, $HEIGHT), 512.0), 64.0))",
			"HEIGHT": "floor(max(min(min($WIDTH, $HEIGHT), 512.0), 64.0))"
		},
		{}
	]
}*/

// Web source: src/feedback.frag (loop), src/blit.frag (view), src/seed.frag (first frame).
// Pass 0 counts frames since start/reset. Pass 1 is the square feedback loop.
// Pass 2 cover-crops that square onto the layer and applies the view color.
// View color is not written back, matching the site (color mode is display-only).
//
// Pass 1: sim capped at FEEDBACK_CAP px so Highest matches Draft loop behaviour; pass 2 upscales.

#define FEEDBACK_CAP 512.0
#define TILT_SNAP_DEG 3.0
#define SPLIT_FULL_DEG 8.0
#define DEG_TO_RAD 0.017453292519943295
#define NOISE_BLOOM_FRAMES 200.0
#define NOISE_SETTLE 0.25
#define SMEAR_MIX 0.08

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float hashTime(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + fract(TIME) * 6.2831853) * 43758.5453);
}

float snappedTiltDeg() {
	return (abs(tilt) <= TILT_SNAP_DEG) ? 0.0 : tilt;
}

vec2 lookAtOffset() {
	return vec2(panX, panY);
}


float rgbSplitAmount() {
	float deg = snappedTiltDeg();
	if (deg == 0.0) return 0.0;
	return min(1.0, abs(deg) / SPLIT_FULL_DEG);
}

float minSide() {
	return min(RENDERSIZE.x, RENDERSIZE.y);
}

float feedbackBufSide() {
	return min(minSide(), FEEDBACK_CAP);
}

float destAspect() {
	return RENDERSIZE.x / max(RENDERSIZE.y, 1.0);
}

vec2 safeUv(vec2 uv) {
	float inset = 3.0 / max(minSide(), 1.0);
	return clamp(uv, vec2(inset), vec2(1.0 - inset));
}

float warpInside(vec2 srcUv) {
	return step(0.0, srcUv.x) * step(srcUv.x, 1.0) * step(0.0, srcUv.y) * step(srcUv.y, 1.0);
}

// Inset reads — stops GPU clamp-to-edge blacks from replicating through the warp (CRT pattern).
vec3 bufAt(vec2 uv) {
	return IMG_NORM_PIXEL(feedbackBuffer, safeUv(uv)).rgb;
}

vec2 screenToSquare(vec2 uv, float aspect) {
	if (aspect > 1.0) {
		uv.y = (uv.y - 0.5) / aspect + 0.5;
	} else if (aspect < 1.0) {
		uv.x = (uv.x - 0.5) * aspect + 0.5;
	}
	return uv;
}

vec3 seedColor(vec2 simUv) {
	vec2 px = simUv * feedbackBufSide();
	float triad = floor(px.x);
	vec3 phosphor =
		mod(triad, 3.0) < 1.0
			? vec3(1.0, 0.0, 0.0)
			: mod(triad, 3.0) < 2.0
				? vec3(0.0, 1.0, 0.0)
				: vec3(0.0, 0.0, 1.0);
	vec3 grain = vec3(hash(px), hash(px + 19.17), hash(px + 53.91)) * 0.045;
	return phosphor * 0.018 + grain;
}

vec2 warpUv(vec2 uv) {
	float tiltRad = snappedTiltDeg() * DEG_TO_RAD;
	vec2 center = vec2(0.5) + lookAtOffset();
	float z = max(zoom, 0.001);
	vec2 p = (uv - center) / z;
	if (abs(tiltRad) > 0.000001) {
		float c = cos(tiltRad);
		float s = sin(tiltRad);
		p = vec2(c * p.x - s * p.y, s * p.x + c * p.y);
	}
	return p + center;
}

vec3 rgb2hsv(vec3 c) {
	vec4 K = vec4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
	vec4 p = mix(vec4(c.bg, K.wz), vec4(c.gb, K.xy), step(c.b, c.g));
	vec4 q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r));
	float d = q.x - min(q.w, q.y);
	float e = 1.0e-10;
	return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

vec3 hsv2rgb(vec3 c) {
	vec4 K = vec4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	vec3 p = abs(fract(c.xxx + K.xyz) * 6.0 - K.www);
	return c.z * mix(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
}

vec3 applyContrastHue(vec3 rgb, float hueShift) {
	rgb = (rgb - 0.5) * contrast + 0.5;
	vec3 hsv = rgb2hsv(clamp(rgb, 0.0, 1.0));
	hsv.x = fract(hsv.x + hueShift);
	return hsv2rgb(hsv);
}

vec3 sampleChromatic(vec2 baseUv) {
	vec2 dir = normalize(baseUv - vec2(0.5) - lookAtOffset() + 1.0e-5);
	float camSplit = rgbSplit * rgbSplitAmount();
	vec2 ph = vec2(phosphorSplit, 0.0);
	float r = bufAt(baseUv + dir * camSplit + ph).r;
	float g = bufAt(baseUv).g;
	float b = bufAt(baseUv - dir * camSplit - ph).b;
	return vec3(r, g, b);
}

float lumaOf(vec3 c) {
	return dot(c, vec3(0.299, 0.587, 0.114));
}

float desaturateLuma(float L) {
	L = clamp(L, 0.0, 1.0);
	L = max(L - 0.04, 0.0) / 0.96;
	L = (L - 0.5) * 2.2 + 0.5;
	L = clamp(L, 0.0, 1.0);
	L = pow(L, 0.82);
	L = 1.0 - pow(1.0 - L, 1.18);
	return clamp(L, 0.0, 1.0);
}

vec3 bwTone(vec3 gray) {
	return vec3(desaturateLuma(gray.r));
}

vec3 invertKeepBlack(vec3 col) {
	float L = lumaOf(col);
	if (L < 0.14) return vec3(0.0);

	vec3 lifted = max(col - vec3(0.14), vec3(0.0)) / 0.86;
	vec3 inv = vec3(1.0) - lifted;
	float w = smoothstep(0.14, 0.3, L);
	inv *= w;
	if (lumaOf(inv) < 0.06) return vec3(0.0);
	return inv;
}

vec3 applyBaseColorMode(vec3 col, float base) {
	if (base < 0.5) return col;

	vec3 gray = vec3(lumaOf(col));
	gray = bwTone(gray);

	if (base < 1.5) {
		float r = max(0.0, col.r - max(col.g, col.b));
		return clamp(gray + vec3(r, 0.0, 0.0), 0.0, 1.0);
	}
	if (base < 2.5) {
		float g = max(0.0, col.g - max(col.r, col.b));
		return clamp(gray + vec3(0.0, g, 0.0), 0.0, 1.0);
	}
	float b = max(0.0, col.b - max(col.r, col.g));
	return clamp(gray + vec3(0.0, 0.0, b), 0.0, 1.0);
}

vec3 applyColorMode(vec3 col, float mode) {
	float base = mod(mode, 4.0);
	col = applyBaseColorMode(col, base);
	if (mode >= 3.5) col = invertKeepBlack(col);
	return col;
}

void main() {
	if (PASSINDEX == 0) {
		vec4 s = IMG_NORM_PIXEL(loopState, vec2(0.5));
		// If loopState alpha does not persist in the host, TIME still advances while playing.
		float started = max(step(1.5, s.a), step(0.0001, TIME));
		float prevClear = s.a - step(1.5, s.a) * 2.0;
		float clearNow = clearLoop > 0.5 ? 1.0 : 0.0;
		float clearEdge = step(0.5, clearNow) * (1.0 - step(0.5, prevClear));
		float doSeed = max(clearEdge, 1.0 - started);
		float hue = fract(s.r + hueRate);
		float frames = min(s.g + 1.0, NOISE_BLOOM_FRAMES);
		if (doSeed > 0.5) {
			hue = 0.0;
			frames = 0.0;
		}
		gl_FragColor = vec4(hue, frames, doSeed, 2.0 + clearNow);
	} else if (PASSINDEX == 1) {
		vec2 simUv = safeUv(isf_FragNormCoord);
		vec2 srcUv = warpUv(simUv);
		float inWarp = warpInside(srcUv);

		vec4 state = IMG_NORM_PIXEL(loopState, vec2(0.5));
		vec3 prev = bufAt(simUv).rgb;
		vec3 persisted = prev * decay;

		vec3 incoming = vec3(0.0);
		if (inWarp > 0.5) {
			vec3 chroma = applyContrastHue(sampleChromatic(srcUv), state.r);
			vec3 smear = bufAt(srcUv);
			incoming = mix(chroma, smear, SMEAR_MIX);
		}

		float frames = state.g;
		float prevLuma = dot(prev, vec3(0.333));
		float dim = 1.0 - clamp(prevLuma, 0.0, 1.0);
		float noiseAmt = noise * ((frames < NOISE_BLOOM_FRAMES) ? 1.0 : NOISE_SETTLE);
		float voidMask = max(inWarp, step(0.03, prevLuma));
		vec2 nUv = simUv * 1920.0;
		vec3 n =
			vec3(hashTime(nUv), hashTime(nUv + 19.17), hashTime(nUv + 53.91)) *
			noiseAmt *
			voidMask *
			(1.0 + dim * 2.5);

		vec3 col = persisted + incoming * gain + n;
		float luma = dot(col, vec3(0.299, 0.587, 0.114));
		col /= 1.0 + max(0.0, luma - 0.62) * 5.0;
		col = max(col - 0.01, 0.0);
		col = clamp(col, 0.0, 1.0);

		vec3 seeded = seedColor(simUv);
		// Seed only at bootstrap (pass-1 counter and FRAMEINDEX guard stuck loopState).
		float booted = max(state.g, float(FRAMEINDEX));
		float seedMix = step(0.5, state.b) * (1.0 - step(0.5, booted));
		col = mix(col, seeded, seedMix);
		gl_FragColor = vec4(col, 1.0);
	} else {
		vec2 simUv = screenToSquare(isf_FragNormCoord, destAspect());
		float simInset = 3.0 / max(FEEDBACK_CAP, 64.0);
		simUv = clamp(simUv, vec2(simInset), vec2(1.0 - simInset));
		vec3 col = IMG_NORM_PIXEL(feedbackBuffer, simUv).rgb;
		col = applyColorMode(col, float(colorMode));
		gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
	}
}
