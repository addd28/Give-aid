import 'package:flutter/material.dart';

import 'account.dart';
import 'api.dart';
import 'discover.dart';
import 'explore.dart';
import 'feed.dart';
import 'home.dart';
import 'ui.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  runApp(const GiveAidApp());
}

class GiveAidApp extends StatefulWidget {
  const GiveAidApp({super.key, this.api});
  final GiveAidApi? api;

  @override
  State<GiveAidApp> createState() => _GiveAidAppState();
}

class _GiveAidAppState extends State<GiveAidApp> {
  late final GiveAidApi api = widget.api ?? GiveAidApi();

  @override
  void initState() {
    super.initState();
    api.load();
  }

  @override
  void dispose() {
    if (widget.api == null) api.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => MaterialApp(
    title: 'GIVE-AID',
    locale: const Locale('en', 'US'),
    supportedLocales: const [Locale('en', 'US')],
    debugShowCheckedModeBanner: false,
    theme: ThemeData(
      useMaterial3: true,
      colorScheme: ColorScheme.fromSeed(
        seedColor: teal,
        primary: teal,
        secondary: terracotta,
        surface: Colors.white,
        onSurface: ink,
      ),
      scaffoldBackgroundColor: canvas,
      appBarTheme: const AppBarTheme(
        backgroundColor: canvas,
        foregroundColor: navy,
        elevation: 0,
        scrolledUnderElevation: 0,
        titleTextStyle: TextStyle(
          fontSize: 25,
          fontWeight: FontWeight.w800,
          letterSpacing: -.6,
          color: navy,
        ),
      ),
      cardTheme: CardThemeData(
        color: Colors.white,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(20),
          side: const BorderSide(color: edge),
        ),
      ),
      navigationBarTheme: NavigationBarThemeData(
        backgroundColor: Colors.white,
        indicatorColor: mint,
        elevation: 0,
        height: 69,
        labelTextStyle: WidgetStateProperty.resolveWith(
          (states) => TextStyle(
            color: states.contains(WidgetState.selected) ? teal : muted,
            fontWeight: states.contains(WidgetState.selected)
                ? FontWeight.w800
                : FontWeight.w600,
            fontSize: 12,
          ),
        ),
        iconTheme: WidgetStateProperty.resolveWith(
          (states) => IconThemeData(
            color: states.contains(WidgetState.selected) ? teal : muted,
            size: 23,
          ),
        ),
      ),
      tabBarTheme: const TabBarThemeData(
        labelColor: terracotta,
        unselectedLabelColor: muted,
        indicatorColor: terracotta,
        dividerColor: edge,
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: const Size(0, 48),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(14),
          ),
          textStyle: const TextStyle(fontWeight: FontWeight.w700),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: terracotta,
          textStyle: const TextStyle(fontWeight: FontWeight.w700),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: Colors.white,
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(14)),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(14),
          borderSide: const BorderSide(color: edge),
        ),
      ),
      textTheme: const TextTheme(
        headlineLarge: TextStyle(
          fontSize: 34,
          height: 1.07,
          fontWeight: FontWeight.w800,
          letterSpacing: -1.4,
          color: navy,
        ),
        headlineMedium: TextStyle(
          fontSize: 27,
          height: 1.16,
          fontWeight: FontWeight.w800,
          letterSpacing: -.6,
          color: navy,
        ),
        titleLarge: TextStyle(
          fontSize: 22,
          height: 1.2,
          fontWeight: FontWeight.w800,
          letterSpacing: -.45,
          color: ink,
        ),
        titleMedium: TextStyle(
          fontSize: 16,
          height: 1.3,
          fontWeight: FontWeight.w700,
          color: ink,
        ),
        bodyLarge: TextStyle(fontSize: 16, height: 1.45, color: ink),
        bodyMedium: TextStyle(fontSize: 14, height: 1.4, color: muted),
      ),
    ),
    home: MobileHome(api: api),
  );
}

class MobileHome extends StatefulWidget {
  const MobileHome({super.key, required this.api});
  final GiveAidApi api;

  @override
  State<MobileHome> createState() => _MobileHomeState();
}

class _MobileHomeState extends State<MobileHome> {
  int selected = 0;
  final visited = <int>{0};

  void select(int index) => setState(() {
    selected = index;
    visited.add(index);
  });

  void search() => showPage(
    context,
    AppPage(
      title: 'Find campaigns',
      body: CampaignList(api: widget.api, autofocusSearch: true),
    ),
  );

  void account() => showPage(
    context,
    AppPage(
      title: 'Account',
      body: AccountTab(api: widget.api),
    ),
  );

  late final pages = <Widget>[
    Landing(api: widget.api, onGive: () => select(1)),
    GivingPage(api: widget.api),
    NewsFeed(api: widget.api),
    ExplorePage(api: widget.api, onSearch: search),
  ];

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: selected == 0
          ? const _Brand()
          : Text(const ['', 'Give', 'News', 'Explore'][selected]),
      actions: [
        if (selected < 2)
          IconButton(
            tooltip: 'Find campaigns',
            icon: const Icon(Icons.search_rounded),
            onPressed: search,
          ),
        IconButton(
          tooltip: 'Account',
          icon: const Icon(Icons.account_circle_outlined),
          onPressed: account,
        ),
        const SizedBox(width: 10),
      ],
    ),
    body: SafeArea(
      top: false,
      bottom: false,
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 680),
          child: IndexedStack(
            index: selected,
            children: [
              for (var i = 0; i < pages.length; i++)
                visited.contains(i) ? pages[i] : const SizedBox(),
            ],
          ),
        ),
      ),
    ),
    bottomNavigationBar: DecoratedBox(
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(top: BorderSide(color: edge)),
      ),
      child: Center(
        heightFactor: 1,
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 680),
          child: NavigationBar(
            selectedIndex: selected,
            onDestinationSelected: select,
            destinations: const [
              NavigationDestination(
                icon: Icon(Icons.home_outlined),
                selectedIcon: Icon(Icons.home_rounded),
                label: 'Home',
              ),
              NavigationDestination(
                icon: Icon(Icons.favorite_border_rounded),
                selectedIcon: Icon(Icons.favorite_rounded),
                label: 'Give',
              ),
              NavigationDestination(
                icon: Icon(Icons.article_outlined),
                selectedIcon: Icon(Icons.article_rounded),
                label: 'News',
              ),
              NavigationDestination(
                icon: Icon(Icons.explore_outlined),
                selectedIcon: Icon(Icons.explore_rounded),
                label: 'Explore',
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class _Brand extends StatelessWidget {
  const _Brand();

  @override
  Widget build(BuildContext context) => const Row(
    children: [
      DecoratedBox(
        decoration: BoxDecoration(
          color: teal,
          borderRadius: BorderRadius.all(Radius.circular(12)),
        ),
        child: Padding(
          padding: EdgeInsets.all(8),
          child: Icon(
            Icons.volunteer_activism_outlined,
            size: 20,
            color: Colors.white,
          ),
        ),
      ),
      SizedBox(width: 9),
      Text(
        'GIVE-AID',
        style: TextStyle(
          fontSize: 21,
          fontWeight: FontWeight.w900,
          letterSpacing: .4,
        ),
      ),
    ],
  );
}
