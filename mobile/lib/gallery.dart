import 'package:flutter/material.dart';

import 'api.dart';
import 'ui.dart';

class GalleryPage extends StatelessWidget {
  const GalleryPage({super.key, required this.api});
  final GiveAidApi api;

  @override
  Widget build(BuildContext context) => AppPage(
    title: 'Photo gallery',
    body: ResultList(
      empty: 'No campaign photos have been published.',
      load: (page, _) => api.get('/api/gallery', query: {'page': '$page'}),
      row: (context, row) => Card(
        clipBehavior: Clip.antiAlias,
        margin: const EdgeInsets.only(bottom: 14),
        child: InkWell(
          onTap: () => showPage(context, _GalleryPhoto(api: api, row: row)),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Cover(row.str('imageUrl'), api.base, height: 200),
              Padding(
                padding: const EdgeInsets.all(14),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      row.str('programmeTitle', 'Campaign photo'),
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    if (row.str('caption').isNotEmpty) Text(row.str('caption')),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class _GalleryPhoto extends StatelessWidget {
  const _GalleryPhoto({required this.api, required this.row});
  final GiveAidApi api;
  final Json row;

  @override
  Widget build(BuildContext context) {
    final uri = webUri(api.base, row.str('imageUrl'));
    return AppPage(
      title: 'Campaign photo',
      body: Column(
        children: [
          Expanded(
            child: ColoredBox(
              color: navy,
              child: Center(
                child: uri == null
                    ? const Icon(
                        Icons.broken_image_outlined,
                        color: Colors.white,
                      )
                    : InteractiveViewer(
                        maxScale: 4,
                        child: Image.network(
                          '$uri',
                          fit: BoxFit.contain,
                          width: double.infinity,
                          semanticLabel: row.str(
                            'caption',
                            row.str('programmeTitle', 'Campaign photo'),
                          ),
                          errorBuilder: (_, _, _) => const Center(
                            child: Icon(
                              Icons.broken_image_outlined,
                              color: Colors.white,
                            ),
                          ),
                        ),
                      ),
              ),
            ),
          ),
          if (row.str('caption').isNotEmpty)
            Padding(
              padding: const EdgeInsets.all(16),
              child: Text(row.str('caption'), textAlign: TextAlign.center),
            ),
        ],
      ),
    );
  }
}
