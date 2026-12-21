<script lang="ts">
	import { page } from '$app/state';
	import PhotoLightbox from '#lib/components/photo-lightbox.svelte';
	import { Badge } from '#lib/components/ui/badge';
	import { Button } from '#lib/components/ui/button';
	import { Separator } from '#lib/components/ui/separator';
	import { activePageLanguage, resolveProjectImageSrc } from '#lib/languages';
	import { mediaUrl } from '#lib/media-url';
	import type { Shot } from '#lib/profile';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	const project = $derived(data.project);
	const pageLanguage = $derived(activePageLanguage(page.url, page.shallow?.url));
	const heroSrc = $derived(
		mediaUrl(resolveProjectImageSrc(project.slug, project.image.src, pageLanguage.tag))
	);
	const shots = $derived(
		[project.image, ...project.gallery]
			.filter((shot) => !shot.video)
			.map((shot) => ({
				...shot,
				src: mediaUrl(resolveProjectImageSrc(project.slug, shot.src, pageLanguage.tag))
			}))
	);
	let photo = $state<number | null>(null);

	function openShot(shot: Shot) {
		const index = shots.findIndex((item) => item.alt === shot.alt);
		if (index >= 0) photo = index;
	}

	function toggleClip(video: HTMLVideoElement) {
		if (video.paused) void video.play();
		else video.pause();
	}
</script>

{#snippet clipSources(shot: Shot)}
	{#if shot.video}
		<source src={shot.video} type="video/webm" />
	{/if}
	{#if shot.captions}
		<track kind="captions" srclang="en" label="English" src={shot.captions} />
	{/if}
{/snippet}

{#snippet clip(shot: Shot, poster: string, compact = false)}
	{#if compact}
		<div class="relative overflow-hidden rounded-xl border bg-muted">
			<!-- Poster sizes the tile like a gallery still; clip fills the same box. No controls — they add height. -->
			<img
				src={poster}
				alt=""
				aria-hidden="true"
				class="block max-h-[32rem] w-full bg-muted object-center {shot.fit === 'contain'
					? 'object-contain'
					: 'object-cover'}"
			/>
			<video
				class="absolute inset-0 h-full w-full cursor-pointer object-cover object-center"
				muted={!shot.sound}
				playsinline
				preload="metadata"
				{poster}
				aria-label={shot.alt}
				onclick={(event) => toggleClip(event.currentTarget)}
			>
				{@render clipSources(shot)}
			</video>
		</div>
	{:else}
		<video
			class="w-full rounded-xl border bg-muted"
			controls
			muted
			playsinline
			preload="metadata"
			{poster}
			aria-label={shot.alt}
		>
			{@render clipSources(shot)}
		</video>
	{/if}
{/snippet}

<svelte:head>
	<title>{project.title} — Peter Huba</title>
	<meta name="description" content={project.summary} />
</svelte:head>

<article class="mx-auto flex w-full max-w-6xl flex-col gap-10 px-5 py-10">
	<header class="flex max-w-3xl flex-col gap-4">
		<p class="text-xs tracking-wide text-muted-foreground uppercase">{project.eyebrow}</p>
		<h1 class="notranslate font-serif text-5xl tracking-tight text-balance">{project.title}</h1>
		<p class="text-lg leading-relaxed text-foreground/85">{project.summary}</p>
	</header>

	<figure class="flex flex-col gap-2">
		{#if project.image.video}
			{@render clip(project.image, heroSrc)}
		{:else}
			<button
				type="button"
				class="overflow-hidden rounded-xl border text-left"
				aria-label="View larger: {project.image.alt}"
				onclick={() => openShot(project.image)}
			>
				<img src={heroSrc} alt="" class="w-full" />
			</button>
		{/if}
		<figcaption class="text-sm leading-relaxed text-muted-foreground">
			{project.image.alt}
		</figcaption>
	</figure>

	<div class="grid gap-10 md:grid-cols-[16rem_1fr]">
		<div class="flex flex-col gap-6 text-sm">
			<div class="flex flex-col gap-1">
				<p class="text-muted-foreground">Role</p>
				<p>{project.role}</p>
			</div>
			<div class="flex flex-col gap-1">
				<p class="text-muted-foreground">When</p>
				<p>{project.when}</p>
			</div>
			<div class="flex flex-col gap-1">
				<p class="text-muted-foreground">Context</p>
				<p>{project.context}</p>
			</div>
			{#if project.href || (project.extraLinks?.length ?? 0) > 0}
				<div class="flex flex-col gap-2">
					{#if project.href}
						<Button href={project.href} target="_blank" rel="noreferrer">
							{project.hrefLabel}
						</Button>
					{/if}
					{#each project.extraLinks ?? [] as link (link.href)}
						<Button
							variant="outline"
							href={link.href}
							target={link.download ? undefined : '_blank'}
							rel={link.download ? undefined : 'noreferrer'}
							download={link.download ? '' : undefined}
						>
							{link.label}
						</Button>
					{/each}
				</div>
			{/if}
		</div>

		<div class="flex flex-col gap-8">
			<section class="flex flex-col gap-3">
				<h2 class="font-serif text-3xl">What I did</h2>
				<ul class="flex list-disc flex-col gap-2 ps-5 leading-relaxed">
					{#each project.did as item (item)}
						<li>{item}</li>
					{/each}
				</ul>
			</section>

			{#if project.note}
				<p class="rounded-xl bg-muted px-4 py-3 text-sm leading-relaxed">{project.note}</p>
			{/if}

			<div class="flex flex-col gap-3">
				<h2 class="font-serif text-2xl">Technologies</h2>
				<div class="notranslate flex flex-wrap gap-1.5">
					{#each project.stack as item (item)}
						<Badge variant="secondary" class="notranslate">{item}</Badge>
					{/each}
				</div>
			</div>
		</div>
	</div>

	{#if project.gallery.length}
		<Separator />
		<div class="grid gap-6 md:grid-cols-2">
			{#each project.gallery as shot (shot.video ?? shot.src)}
				<figure class="flex flex-col gap-2">
					{#if shot.video}
						{@render clip(shot, mediaUrl(shot.src), true)}
					{:else}
						<button
							type="button"
							class="group cursor-pointer overflow-hidden rounded-xl border text-left"
							aria-label="View larger: {shot.alt}"
							onclick={() => openShot(shot)}
						>
							<img
								src={mediaUrl(shot.src)}
								alt=""
								class="max-h-[32rem] w-full bg-muted object-center transition-transform duration-500 group-hover:scale-105 {shot.fit ===
								'contain'
									? 'object-contain'
									: 'object-cover'}"
							/>
						</button>
					{/if}
					<figcaption class="text-sm leading-relaxed text-muted-foreground">{shot.alt}</figcaption>
				</figure>
			{/each}
		</div>
	{/if}

	<PhotoLightbox {shots} bind:index={photo} />
</article>
