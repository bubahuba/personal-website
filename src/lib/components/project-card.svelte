<script lang="ts">
	import { page } from '$app/state';
	import { Badge } from '#lib/components/ui/badge';
	import {
		Card,
		CardContent,
		CardDescription,
		CardHeader,
		CardTitle
	} from '#lib/components/ui/card';
	import { activePageLanguage, resolveProjectImageSrc } from '#lib/languages';
	import { mediaUrl } from '#lib/media-url';
	import type { Project } from '#lib/profile';

	let { project }: { project: Project } = $props();

	const pageLanguage = $derived(activePageLanguage(page.url, page.shallow?.url));
	const imageSrc = $derived(
		mediaUrl(resolveProjectImageSrc(project.slug, project.image.src, pageLanguage.tag))
	);
</script>

<a href="/work/{project.slug}" class="group block h-full">
	<Card class="h-full pt-0!">
		<div class="home-photo aspect-[16/10] overflow-hidden">
			<img
				src={imageSrc}
				alt={project.image.alt}
				class="h-full w-full object-cover motion-safe:transition-transform motion-safe:duration-500 motion-safe:group-hover:scale-105 {project.image.focus ===
				'center'
					? 'object-center'
					: 'object-top'}"
			/>
		</div>
		<CardHeader>
			<p class="text-xs tracking-wide text-muted-foreground uppercase">{project.eyebrow}</p>
			<CardTitle class="font-serif text-2xl notranslate">{project.title}</CardTitle>
			<CardDescription>{project.summary}</CardDescription>
		</CardHeader>
		<CardContent>
			<div class="flex flex-wrap gap-1.5">
				{#each project.stack.slice(0, 4) as item (item)}
					<Badge variant="secondary" class="notranslate">{item}</Badge>
				{/each}
			</div>
		</CardContent>
	</Card>
</a>
