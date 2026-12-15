# Pixel 8 session 2026-12-15, commit 2b46d7bc

Android 17, serial 10.0.0.74:44063, the -p:AvonicPerf=true Release APK. Cases: pages-off (done, 714 s), lookup-off (done, 15 s), alloc (done, 103 s), img-off (done, 44 s), img-on (done, 42 s).

## #350: page costs, merged (before) and flattened (after)

Android (API level 37), Arm64, 9 cores, .NET 10.0.15

| Page | Elements | First | Later | Layout (later) |
|---|---:|---:|---:|---:|
| sink | 4008 | 1578 | 748 | 0 |
| ion-datetime | 2967 | 839 | 549 | 0 |
| datetime-x4 | 1176 | 222 | 203 | 0 |
| datetime-x4-grid | 1156 | 226 | 195 | 0 |
| datetime-x2 | 600 | 166 | 162 | 0 |
| datetime-x2-grid | 590 | 154 | 154 | 0 |
| ion-input | 576 | 153 | 131 | 0 |
| ion-textarea | 539 | 145 | 126 | 0 |
| ion-select | 518 | 112 | 124 | 0 |
| ion-content | 646 | 143 | 124 | 0 |
| ion-item-sliding | 459 | 102 | 123 | 0 |
| ion-radio | 527 | 126 | 114 | 0 |
| ion-range | 619 | 118 | 114 | 0 |
| datetime-x1 | 297 | 68 | 113 | 0 |
| ion-list | 511 | 108 | 110 | 0 |
| ion-app | 530 | 117 | 109 | 0 |
| showcase | 425 | 648 | 104 | 0 |
| gesture | 503 | 97 | 102 | 0 |
| ion-reorder | 572 | 140 | 102 | 0 |
| ion-datetime-button | 585 | 109 | 98 | 0 |
| ion-toggle | 521 | 147 | 96 | 0 |
| ion-item | 296 | 98 | 95 | 0 |
| ion-refresher | 368 | 88 | 91 | 0 |
| ion-segment | 418 | 131 | 86 | 0 |
| ion-infinite-scroll | 340 | 106 | 86 | 0 |
| ion-button | 453 | 97 | 84 | 0 |
| ion-breadcrumbs | 429 | 78 | 82 | 0 |
| ion-img | 392 | 89 | 76 | 0 |
| ion-menu | 260 | 85 | 74 | 0 |
| ion-input-otp | 188 | 75 | 73 | 0 |
| ion-grid | 149 | 58 | 71 | 0 |
| ion-loading | 159 | 74 | 70 | 0 |
| ion-toolbar | 328 | 73 | 67 | 0 |
| ion-accordion | 234 | 81 | 67 | 0 |
| ion-checkbox | 331 | 96 | 66 | 0 |
| ion-tabs | 219 | 61 | 60 | 0 |
| ion-alert | 146 | 39 | 58 | 0 |
| ion-label | 204 | 49 | 56 | 0 |
| datetime-x1-grid | 292 | 64 | 56 | 0 |
| ion-chip | 258 | 75 | 55 | 0 |
| ion-split-pane | 260 | 115 | 51 | 0 |
| ion-progress-bar | 148 | 41 | 50 | 0 |
| ion-modal | 169 | 79 | 44 | 0 |
| ion-popover | 133 | 62 | 44 | 0 |
| ion-note | 187 | 70 | 43 | 0 |
| ion-action-sheet | 133 | 59 | 42 | 0 |
| ion-badge | 163 | 46 | 41 | 0 |
| ion-searchbar | 175 | 45 | 39 | 0 |
| ion-card | 158 | 51 | 35 | 0 |
| overlays | 146 | 55 | 34 | 0 |
| ion-toast | 146 | 68 | 34 | 0 |
| typography | 77 | 33 | 34 | 0 |
| ion-back-button | 212 | 42 | 34 | 0 |
| ion-nav | 161 | 39 | 33 | 0 |
| ion-skeleton-text | 116 | 30 | 32 | 0 |
| ion-text | 100 | 34 | 31 | 0 |
| ion-fab | 116 | 35 | 28 | 0 |
| ion-picker | 120 | 55 | 28 | 0 |
| ion-spinner | 48 | 25 | 18 | 0 |
| ion-ripple-effect | 24 | 16 | 14 | 0 |
| color | 55 | 20 | 13 | 0 |
| ion-icon | 43 | 22 | 13 | 0 |
| **all 62** | | 8077 | 5794 | 0 |

datetime-month: month changes

| | Round 1 | Round 2 | Round 3 | Later rounds |
|---|---:|---:|---:|---:|
| Changes | 20 | 20 | 20 | 40 |
| First frame drawn, median (ms) | 11 | 11 | 10 | 10 |
| First frame drawn, most | 16 | 14 | 14 | 14 |
| Heading shows the month, median | 384 | 385 | 383 | 384 |
| Heading shows the month, most | 401 | 390 | 402 | 402 |
| Longest gap, median | 28 | 28 | 27 | 28 |
| Longest gap, most | 43 | 42 | 43 | 43 |
| Gap between frames, median | 15.8 | 15.9 | 15.8 | 15.8 |
| Gaps over 16.7 ms, per round | 54 | 56 | 54 | 55 |
| Gaps over 33 ms, per round | 1 | 1 | 2 | 1.5 |

datetime-month-grid: month changes

| | Round 1 | Round 2 | Round 3 | Later rounds |
|---|---:|---:|---:|---:|
| Changes | 20 | 20 | 20 | 40 |
| First frame drawn, median (ms) | 30 | 27 | 31 | 29 |
| First frame drawn, most | 105 | 35 | 38 | 38 |
| Heading shows the month, median | 113 | 115 | 114 | 115 |
| Heading shows the month, most | 203 | 124 | 122 | 124 |
| Longest gap, median | 24 | 26 | 25 | 26 |
| Longest gap, most | 77 | 33 | 35 | 35 |
| Gap between frames, median | 15.8 | 15.8 | 15.8 | 15.8 |
| Gaps over 16.7 ms, per round | 41 | 39 | 36 | 37.5 |
| Gaps over 33 ms, per round | 3 | 1 | 1 | 1 |

checks

- platform: accessibility off, touch exploration off, services: none
- showcase: round 1, after: busy: 2.1 s, cpu 1032 ms, ui thread 960 ms, passes 0, frames 130 longest 18.5 ms, default post 20/20 median 0.2 max 4.6 ms, background post 20/20 median 0.4 max 7.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 10.8 MB, tree 212, peers 4, left page alive, out of the tree, 425 visuals, 0 peers, then collected
- ion-ripple-effect: round 1, after: busy: 2.1 s, cpu 1014 ms, ui thread 960 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 10.8 MB, tree 212, peers 4, left page alive, out of the tree, 24 visuals, 0 peers, then collected
- kitchen sink: round 1, after: busy: 2.3 s, cpu 1200 ms, ui thread 1120 ms, passes 0, frames 131 longest 19.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 4008 visuals, 0 peers, then collected
- color: round 1, after: busy: 2.1 s, cpu 1008 ms, ui thread 970 ms, passes 0, frames 130 longest 16.4 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 55 visuals, 0 peers, then collected
- ion-icon: round 1, after: busy: 2.1 s, cpu 1071 ms, ui thread 1020 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 43 visuals, 0 peers, then collected
- gesture: round 1, after: busy: 2.1 s, cpu 1055 ms, ui thread 1000 ms, passes 0, frames 132 longest 16.8 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 503 visuals, 0 peers, then collected
- overlays: round 1, after: busy: 2.1 s, cpu 967 ms, ui thread 920 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 8.4 ms, gc 0/0/0, gc pause 0.0 ms, heap 15.1 MB, tree 212, peers 4, left page gone
- ion-item: round 1, after: busy: 2.1 s, cpu 1002 ms, ui thread 940 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 296 visuals, 0 peers, then collected
- ion-label: round 1, after: busy: 2.1 s, cpu 1010 ms, ui thread 940 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.9 ms, background post 20/20 median 0.4 max 1.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 204 visuals, 0 peers, then collected
- ion-note: round 1, after: busy: 2.1 s, cpu 988 ms, ui thread 940 ms, passes 0, frames 130 longest 16.6 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 7.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.7 MB, tree 212, peers 4, left page alive, out of the tree, 187 visuals, 0 peers, then collected
- ion-text: round 1, after: busy: 2.1 s, cpu 996 ms, ui thread 930 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.7 MB, tree 212, peers 4, left page alive, out of the tree, 100 visuals, 0 peers, then collected
- ion-list: round 1, after: busy: 2.1 s, cpu 1019 ms, ui thread 960 ms, passes 0, frames 130 longest 16.8 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.7 MB, tree 212, peers 4, left page alive, out of the tree, 511 visuals, 0 peers, then collected
- ion-button: round 1, after: busy: 2.1 s, cpu 1020 ms, ui thread 960 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.7 MB, tree 212, peers 4, left page alive, out of the tree, 453 visuals, 0 peers, then collected
- ion-content: round 1, after: busy: 2.1 s, cpu 1038 ms, ui thread 970 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 646 visuals, 0 peers, then collected
- ion-toolbar: round 1, after: busy: 2.1 s, cpu 1011 ms, ui thread 950 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 328 visuals, 0 peers, then collected
- ion-card: round 1, after: busy: 2.1 s, cpu 1032 ms, ui thread 960 ms, passes 0, frames 129 longest 16.6 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.4 max 1.0 ms, gc 1/0/0, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 158 visuals, 0 peers
- ion-grid: round 1, after: busy: 2.1 s, cpu 1010 ms, ui thread 950 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 7.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.7 MB, tree 212, peers 4, left page alive, out of the tree, 164 visuals, 0 peers, then collected
- ion-spinner: round 1, after: busy: 2.1 s, cpu 995 ms, ui thread 930 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 48 visuals, 0 peers, then collected
- ion-badge: round 1, after: busy: 2.1 s, cpu 996 ms, ui thread 930 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 163 visuals, 0 peers, then collected
- ion-img: round 1, after: busy: 2.2 s, cpu 1084 ms, ui thread 1020 ms, passes 0, frames 132 longest 17.0 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 2.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 392 visuals, 0 peers, then collected
- ion-skeleton-text: round 1, after: busy: 2.1 s, cpu 1008 ms, ui thread 940 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.5 max 7.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-progress-bar: round 1, after: busy: 2.2 s, cpu 1048 ms, ui thread 970 ms, passes 0, frames 132 longest 16.6 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 148 visuals, 0 peers, then collected
- ion-chip: round 1, after: busy: 2.1 s, cpu 1009 ms, ui thread 940 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 7.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 258 visuals, 0 peers, then collected
- ion-checkbox: round 1, after: busy: 2.1 s, cpu 1025 ms, ui thread 960 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 346 visuals, 0 peers, then collected
- ion-toggle: round 1, after: busy: 2.1 s, cpu 1063 ms, ui thread 990 ms, passes 0, frames 131 longest 17.6 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 8.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 521 visuals, 0 peers, then collected
- ion-radio: round 1, after: busy: 2.1 s, cpu 981 ms, ui thread 930 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 527 visuals, 0 peers, then collected
- ion-range: round 1, after: busy: 2.1 s, cpu 1046 ms, ui thread 960 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.7 ms, gc 1/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 619 visuals, 0 peers, then collected
- ion-input: round 1, after: busy: 2.1 s, cpu 1036 ms, ui thread 960 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 576 visuals, 0 peers, then collected
- ion-textarea: round 1, after: busy: 2.2 s, cpu 1053 ms, ui thread 980 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 539 visuals, 0 peers, then collected
- ion-searchbar: round 1, after: busy: 2.1 s, cpu 990 ms, ui thread 920 ms, passes 0, frames 130 longest 17.7 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.5 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 175 visuals, 0 peers, then collected
- ion-input-otp: round 1, after: busy: 2.1 s, cpu 1009 ms, ui thread 940 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 188 visuals, 0 peers, then collected
- ion-segment: round 1, after: busy: 2.1 s, cpu 1029 ms, ui thread 950 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.9 ms, background post 20/20 median 0.4 max 1.1 ms, gc 1/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 418 visuals, 0 peers, then collected
- ion-tabs: round 1, after: busy: 2.1 s, cpu 1017 ms, ui thread 940 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 219 visuals, 0 peers, then collected
- ion-fab: round 1, after: busy: 2.3 s, cpu 1132 ms, ui thread 1040 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/3/3, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-item-sliding: round 1, after: busy: 2.1 s, cpu 1013 ms, ui thread 940 ms, passes 0, frames 131 longest 17.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 459 visuals, 0 peers, then collected
- ion-accordion: round 1, after: busy: 2.1 s, cpu 1049 ms, ui thread 980 ms, passes 0, frames 130 longest 18.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 234 visuals, 0 peers, then collected
- ion-breadcrumbs: round 1, after: busy: 2.1 s, cpu 1053 ms, ui thread 970 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 429 visuals, 0 peers, then collected
- ion-reorder: round 1, after: busy: 2.1 s, cpu 1042 ms, ui thread 980 ms, passes 0, frames 126 longest 16.3 ms, default post 19/19 median 0.2 max 0.4 ms, background post 19/19 median 0.3 max 8.3 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 572 visuals, 0 peers, then collected
- ion-refresher: round 1, after: busy: 2.1 s, cpu 1064 ms, ui thread 990 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 368 visuals, 0 peers, then collected
- ion-infinite-scroll: round 1, after: busy: 2.1 s, cpu 1008 ms, ui thread 940 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 8.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 340 visuals, 0 peers, then collected
- ion-picker: round 1, after: busy: 2.1 s, cpu 1002 ms, ui thread 940 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 8.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 120 visuals, 0 peers, then collected
- ion-toast: round 1, after: busy: 2.1 s, cpu 1040 ms, ui thread 970 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-alert: round 1, after: busy: 2.1 s, cpu 1087 ms, ui thread 1030 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.3 max 1.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-action-sheet: round 1, after: busy: 2.1 s, cpu 994 ms, ui thread 930 ms, passes 0, frames 130 longest 37.5 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.3 max 0.9 ms, gc 1/0/0, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers
- ion-loading: round 1, after: busy: 2.1 s, cpu 1098 ms, ui thread 1020 ms, passes 0, frames 131 longest 16.4 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.4 max 8.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 159 visuals, 0 peers, then collected
- ion-modal: round 1, after: busy: 2.1 s, cpu 1033 ms, ui thread 960 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 169 visuals, 0 peers, then collected
- ion-popover: round 1, after: busy: 2.1 s, cpu 1042 ms, ui thread 970 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.3 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers, then collected
- ion-menu: round 1, after: busy: 2.1 s, cpu 1007 ms, ui thread 950 ms, passes 0, frames 130 longest 16.5 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.8 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-select: round 1, after: busy: 2.1 s, cpu 1044 ms, ui thread 950 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 13.9 MB, tree 212, peers 4, left page alive, out of the tree, 518 visuals, 0 peers, then collected
- ion-datetime: round 1, after: busy: 2.3 s, cpu 1160 ms, ui thread 1060 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.4 max 7.3 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 3909 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-back-button: round 1, after: busy: 2.1 s, cpu 1100 ms, ui thread 1030 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 212 visuals, 0 peers, then collected
- ion-app: round 1, after: busy: 2.1 s, cpu 1022 ms, ui thread 960 ms, passes 0, frames 131 longest 16.4 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 530 visuals, 0 peers, then collected
- typography: round 1, after: busy: 2.1 s, cpu 1095 ms, ui thread 1020 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.4 max 8.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 77 visuals, 0 peers, then collected
- ion-split-pane: round 1, after: busy: 2.1 s, cpu 987 ms, ui thread 920 ms, passes 0, frames 130 longest 19.8 ms, default post 20/20 median 0.3 max 0.6 ms, background post 20/20 median 0.5 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-datetime-button: round 1, after: busy: 2.3 s, cpu 1171 ms, ui thread 1060 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 1/3/3, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 994 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-nav: round 1, after: busy: 2.1 s, cpu 1015 ms, ui thread 930 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 161 visuals, 0 peers, then collected
- datetime-month: round 1, check: 0 frames asked for, page collected, background post 6.8 ms before and 0.5 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month: round 1, after: busy: 2.1 s, cpu 1028 ms, ui thread 960 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 11.2 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page gone
- datetime-x2: round 1, after: busy: 2.3 s, cpu 1175 ms, ui thread 1070 ms, passes 0, frames 130 longest 18.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 1424 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4: round 1, after: busy: 2.4 s, cpu 1165 ms, ui thread 1070 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 1916 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-month-grid: round 1, check: 0 frames asked for, page collected, background post 0.5 ms before and 0.3 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month-grid: round 1, after: busy: 2.1 s, cpu 963 ms, ui thread 900 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 8.4 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page gone
- datetime-x2-grid: round 1, after: busy: 2.4 s, cpu 1172 ms, ui thread 1060 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 0.9 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 590 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4-grid: round 1, after: busy: 2.4 s, cpu 1219 ms, ui thread 1130 ms, passes 0, frames 132 longest 16.4 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 1156 visuals, 0 peers, its scrollers changed 0 times, then collected
- showcase: round 2, after: busy: 2.1 s, cpu 1030 ms, ui thread 960 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 425 visuals, 0 peers, then collected
- ion-ripple-effect: round 2, after: busy: 2.2 s, cpu 1015 ms, ui thread 960 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 24 visuals, 0 peers, then collected
- kitchen sink: round 2, after: busy: 2.3 s, cpu 1146 ms, ui thread 1060 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.2 max 1.8 ms, background post 20/20 median 0.4 max 8.2 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 4008 visuals, 0 peers, then collected
- color: round 2, after: busy: 2.1 s, cpu 1009 ms, ui thread 950 ms, passes 0, frames 131 longest 17.0 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 7.3 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 55 visuals, 0 peers, then collected
- ion-icon: round 2, after: busy: 2.1 s, cpu 1017 ms, ui thread 940 ms, passes 0, frames 130 longest 18.5 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 43 visuals, 0 peers, then collected
- gesture: round 2, after: busy: 2.1 s, cpu 1036 ms, ui thread 970 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 503 visuals, 0 peers, then collected
- overlays: round 2, after: busy: 2.1 s, cpu 959 ms, ui thread 890 ms, passes 0, frames 131 longest 16.9 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 7.7 ms, gc 0/0/0, gc pause 0.0 ms, heap 15.3 MB, tree 212, peers 4, left page gone
- ion-item: round 2, after: busy: 2.1 s, cpu 1018 ms, ui thread 950 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 296 visuals, 0 peers, then collected
- ion-label: round 2, after: busy: 2.1 s, cpu 1085 ms, ui thread 1020 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 9.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 204 visuals, 0 peers, then collected
- ion-note: round 2, after: busy: 2.1 s, cpu 998 ms, ui thread 930 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 8.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 187 visuals, 0 peers, then collected
- ion-text: round 2, after: busy: 2.1 s, cpu 991 ms, ui thread 930 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.3 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 100 visuals, 0 peers, then collected
- ion-list: round 2, after: busy: 2.1 s, cpu 1033 ms, ui thread 970 ms, passes 0, frames 126 longest 16.5 ms, default post 19/19 median 0.2 max 0.4 ms, background post 19/19 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 511 visuals, 0 peers, then collected
- ion-button: round 2, after: busy: 2.1 s, cpu 1044 ms, ui thread 960 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 453 visuals, 0 peers, then collected
- ion-content: round 2, after: busy: 2.1 s, cpu 1029 ms, ui thread 960 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 646 visuals, 0 peers, then collected
- ion-toolbar: round 2, after: busy: 2.1 s, cpu 1029 ms, ui thread 950 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 7.3 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 328 visuals, 0 peers, then collected
- ion-card: round 2, after: busy: 2.1 s, cpu 975 ms, ui thread 910 ms, passes 0, frames 129 longest 38.0 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 7.4 ms, gc 1/0/0, gc pause 0.0 ms, heap 15.0 MB, tree 212, peers 4, left page alive, out of the tree, 158 visuals, 0 peers
- ion-grid: round 2, after: busy: 2.1 s, cpu 1009 ms, ui thread 950 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 164 visuals, 0 peers, then collected
- ion-spinner: round 2, after: busy: 2.1 s, cpu 1010 ms, ui thread 940 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 48 visuals, 0 peers, then collected
- ion-badge: round 2, after: busy: 2.1 s, cpu 1001 ms, ui thread 930 ms, passes 0, frames 130 longest 17.4 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 163 visuals, 0 peers, then collected
- ion-img: round 2, after: busy: 2.1 s, cpu 995 ms, ui thread 930 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 7.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 392 visuals, 0 peers, then collected
- ion-skeleton-text: round 2, after: busy: 2.1 s, cpu 980 ms, ui thread 920 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-progress-bar: round 2, after: busy: 2.1 s, cpu 1030 ms, ui thread 970 ms, passes 0, frames 130 longest 17.7 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 148 visuals, 0 peers, then collected
- ion-chip: round 2, after: busy: 2.0 s, cpu 1015 ms, ui thread 950 ms, passes 0, frames 126 longest 17.7 ms, default post 19/19 median 0.2 max 0.5 ms, background post 19/19 median 0.4 max 8.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 258 visuals, 0 peers, then collected
- ion-checkbox: round 2, after: busy: 2.1 s, cpu 1014 ms, ui thread 940 ms, passes 0, frames 130 longest 18.0 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 8.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 346 visuals, 0 peers, then collected
- ion-toggle: round 2, after: busy: 2.1 s, cpu 1006 ms, ui thread 940 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 521 visuals, 0 peers, then collected
- ion-radio: round 2, after: busy: 2.1 s, cpu 1031 ms, ui thread 960 ms, passes 0, frames 131 longest 17.5 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 527 visuals, 0 peers, then collected
- ion-range: round 2, after: busy: 2.1 s, cpu 1036 ms, ui thread 940 ms, passes 0, frames 130 longest 16.5 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.4 max 0.8 ms, gc 1/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 619 visuals, 0 peers, then collected
- ion-input: round 2, after: busy: 2.1 s, cpu 1013 ms, ui thread 940 ms, passes 0, frames 131 longest 16.8 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 576 visuals, 0 peers, then collected
- ion-textarea: round 2, after: busy: 2.1 s, cpu 1024 ms, ui thread 950 ms, passes 0, frames 129 longest 16.2 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 7.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 539 visuals, 0 peers, then collected
- ion-searchbar: round 2, after: busy: 2.1 s, cpu 990 ms, ui thread 930 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 8.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.3 MB, tree 212, peers 4, left page alive, out of the tree, 175 visuals, 0 peers, then collected
- ion-input-otp: round 2, after: busy: 2.1 s, cpu 1034 ms, ui thread 970 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 188 visuals, 0 peers, then collected
- ion-segment: round 2, after: busy: 2.1 s, cpu 1085 ms, ui thread 1030 ms, passes 0, frames 130 longest 16.5 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 8.7 ms, gc 1/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 418 visuals, 0 peers, then collected
- ion-tabs: round 2, after: busy: 2.1 s, cpu 1050 ms, ui thread 980 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 219 visuals, 0 peers, then collected
- ion-fab: round 2, after: busy: 2.3 s, cpu 1121 ms, ui thread 1030 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-item-sliding: round 2, after: busy: 2.1 s, cpu 1033 ms, ui thread 970 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 459 visuals, 0 peers, then collected
- ion-accordion: round 2, after: busy: 2.1 s, cpu 989 ms, ui thread 930 ms, passes 0, frames 131 longest 17.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 234 visuals, 0 peers, then collected
- ion-breadcrumbs: round 2, after: busy: 2.2 s, cpu 1056 ms, ui thread 990 ms, passes 0, frames 132 longest 19.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.3 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 429 visuals, 0 peers, then collected
- ion-reorder: round 2, after: busy: 2.1 s, cpu 1001 ms, ui thread 940 ms, passes 0, frames 130 longest 18.5 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 572 visuals, 0 peers, then collected
- ion-refresher: round 2, after: busy: 2.2 s, cpu 1090 ms, ui thread 1020 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.4 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 368 visuals, 0 peers, then collected
- ion-infinite-scroll: round 2, after: busy: 2.1 s, cpu 1004 ms, ui thread 950 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.3 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.2 MB, tree 212, peers 4, left page alive, out of the tree, 340 visuals, 0 peers, then collected
- ion-picker: round 2, after: busy: 2.1 s, cpu 985 ms, ui thread 940 ms, passes 0, frames 130 longest 17.7 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 7.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 120 visuals, 0 peers, then collected
- ion-toast: round 2, after: busy: 2.1 s, cpu 1033 ms, ui thread 970 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.6 ms, background post 20/20 median 0.5 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-alert: round 2, after: busy: 2.1 s, cpu 990 ms, ui thread 920 ms, passes 0, frames 129 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 7.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-action-sheet: round 2, after: busy: 2.0 s, cpu 929 ms, ui thread 870 ms, passes 0, frames 125 longest 34.2 ms, default post 19/19 median 0.2 max 25.9 ms, background post 19/19 median 0.3 max 26.0 ms, gc 1/0/0, gc pause 0.0 ms, heap 14.9 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers
- ion-loading: round 2, after: busy: 2.1 s, cpu 1034 ms, ui thread 970 ms, passes 0, frames 131 longest 17.5 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 159 visuals, 0 peers, then collected
- ion-modal: round 2, after: busy: 2.1 s, cpu 1032 ms, ui thread 960 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 169 visuals, 0 peers, then collected
- ion-popover: round 2, after: busy: 2.1 s, cpu 1013 ms, ui thread 940 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers, then collected
- ion-menu: round 2, after: busy: 2.1 s, cpu 1015 ms, ui thread 940 ms, passes 0, frames 131 longest 17.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.0 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-select: round 2, after: busy: 2.1 s, cpu 1015 ms, ui thread 960 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 7.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.1 MB, tree 212, peers 4, left page alive, out of the tree, 518 visuals, 0 peers, then collected
- ion-datetime: round 2, after: busy: 2.3 s, cpu 1154 ms, ui thread 1050 ms, passes 0, frames 131 longest 16.8 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 4254 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-back-button: round 2, after: busy: 2.1 s, cpu 1087 ms, ui thread 1020 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.7 ms, background post 20/20 median 0.3 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 212 visuals, 0 peers, then collected
- ion-app: round 2, after: busy: 2.1 s, cpu 1021 ms, ui thread 950 ms, passes 0, frames 131 longest 17.1 ms, default post 20/20 median 0.3 max 0.3 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 530 visuals, 0 peers, then collected
- typography: round 2, after: busy: 2.1 s, cpu 1082 ms, ui thread 1000 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 8.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 77 visuals, 0 peers, then collected
- ion-split-pane: round 2, after: busy: 2.1 s, cpu 1052 ms, ui thread 990 ms, passes 0, frames 131 longest 17.1 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-datetime-button: round 2, after: busy: 2.3 s, cpu 1150 ms, ui thread 1050 ms, passes 0, frames 131 longest 17.9 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.7 ms, gc 1/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 994 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-nav: round 2, after: busy: 2.1 s, cpu 979 ms, ui thread 900 ms, passes 0, frames 131 longest 16.8 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.5 max 0.7 ms, gc 0/0/0, gc pause 0.0 ms, heap 15.6 MB, tree 212, peers 4, left page gone
- datetime-month: round 2, check: 0 frames asked for, page collected, background post 0.2 ms before and 0.3 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month: round 2, after: busy: 2.1 s, cpu 930 ms, ui thread 880 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page gone
- datetime-x2: round 2, after: busy: 2.4 s, cpu 1177 ms, ui thread 1070 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 1458 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4: round 2, after: busy: 2.3 s, cpu 1126 ms, ui thread 1030 ms, passes 0, frames 131 longest 17.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 2345 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-month-grid: round 2, check: 0 frames asked for, page collected, background post 0.6 ms before and 0.3 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month-grid: round 2, after: busy: 2.1 s, cpu 949 ms, ui thread 890 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page gone
- datetime-x2-grid: round 2, after: busy: 2.3 s, cpu 1137 ms, ui thread 1030 ms, passes 0, frames 130 longest 16.5 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 8.1 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 590 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4-grid: round 2, after: busy: 2.3 s, cpu 1119 ms, ui thread 1020 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 1156 visuals, 0 peers, its scrollers changed 0 times, then collected
- showcase: round 3, after: busy: 2.1 s, cpu 1053 ms, ui thread 970 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 425 visuals, 0 peers, then collected
- ion-ripple-effect: round 3, after: busy: 2.1 s, cpu 1003 ms, ui thread 950 ms, passes 0, frames 130 longest 16.6 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 24 visuals, 0 peers, then collected
- kitchen sink: round 3, after: busy: 2.4 s, cpu 1186 ms, ui thread 1090 ms, passes 0, frames 131 longest 18.1 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 7.3 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.8 MB, tree 212, peers 4, left page alive, out of the tree, 4008 visuals, 0 peers, then collected
- color: round 3, after: busy: 2.1 s, cpu 1039 ms, ui thread 980 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 55 visuals, 0 peers, then collected
- ion-icon: round 3, after: busy: 2.1 s, cpu 985 ms, ui thread 920 ms, passes 0, frames 130 longest 20.0 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 8.3 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 43 visuals, 0 peers, then collected
- gesture: round 3, after: busy: 2.1 s, cpu 1006 ms, ui thread 940 ms, passes 0, frames 131 longest 16.8 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 503 visuals, 0 peers, then collected
- overlays: round 3, after: busy: 2.1 s, cpu 956 ms, ui thread 910 ms, passes 0, frames 131 longest 17.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/0/0, gc pause 0.0 ms, heap 15.7 MB, tree 212, peers 4, left page gone
- ion-item: round 3, after: busy: 2.1 s, cpu 1020 ms, ui thread 950 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 296 visuals, 0 peers, then collected
- ion-label: round 3, after: busy: 2.1 s, cpu 1009 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.6 ms, background post 20/20 median 0.4 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 204 visuals, 0 peers, then collected
- ion-note: round 3, after: busy: 2.1 s, cpu 996 ms, ui thread 940 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 7.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 187 visuals, 0 peers, then collected
- ion-text: round 3, after: busy: 2.1 s, cpu 1024 ms, ui thread 960 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.3 max 0.3 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 100 visuals, 0 peers, then collected
- ion-list: round 3, after: busy: 2.1 s, cpu 1022 ms, ui thread 960 ms, passes 0, frames 126 longest 16.9 ms, default post 19/19 median 0.2 max 0.4 ms, background post 19/19 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 511 visuals, 0 peers, then collected
- ion-button: round 3, after: busy: 2.1 s, cpu 1035 ms, ui thread 980 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 453 visuals, 0 peers, then collected
- ion-content: round 3, after: busy: 2.1 s, cpu 1066 ms, ui thread 1010 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 8.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 646 visuals, 0 peers, then collected
- ion-toolbar: round 3, after: busy: 2.1 s, cpu 1038 ms, ui thread 960 ms, passes 0, frames 131 longest 17.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 328 visuals, 0 peers, then collected
- ion-card: round 3, after: busy: 2.1 s, cpu 1025 ms, ui thread 970 ms, passes 0, frames 129 longest 18.1 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.5 ms, gc 1/0/0, gc pause 0.0 ms, heap 15.4 MB, tree 212, peers 4, left page alive, out of the tree, 158 visuals, 0 peers
- ion-grid: round 3, after: busy: 2.1 s, cpu 1020 ms, ui thread 960 ms, passes 0, frames 131 longest 17.1 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 8.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 164 visuals, 0 peers, then collected
- ion-spinner: round 3, after: busy: 2.1 s, cpu 1018 ms, ui thread 960 ms, passes 0, frames 132 longest 16.4 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.8 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 48 visuals, 0 peers, then collected
- ion-badge: round 3, after: busy: 2.1 s, cpu 1020 ms, ui thread 950 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 163 visuals, 0 peers, then collected
- ion-img: round 3, after: busy: 2.1 s, cpu 1000 ms, ui thread 930 ms, passes 0, frames 131 longest 18.9 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 392 visuals, 0 peers, then collected
- ion-skeleton-text: round 3, after: busy: 2.1 s, cpu 1027 ms, ui thread 950 ms, passes 0, frames 131 longest 16.3 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.3 max 8.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-progress-bar: round 3, after: busy: 2.1 s, cpu 994 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 1.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 148 visuals, 0 peers, then collected
- ion-chip: round 3, after: busy: 2.1 s, cpu 998 ms, ui thread 940 ms, passes 0, frames 130 longest 16.8 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 258 visuals, 0 peers, then collected
- ion-checkbox: round 3, after: busy: 2.1 s, cpu 1010 ms, ui thread 930 ms, passes 0, frames 130 longest 17.6 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 346 visuals, 0 peers, then collected
- ion-toggle: round 3, after: busy: 2.1 s, cpu 1046 ms, ui thread 970 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.8 MB, tree 212, peers 4, left page alive, out of the tree, 521 visuals, 0 peers, then collected
- ion-radio: round 3, after: busy: 2.1 s, cpu 993 ms, ui thread 930 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.8 MB, tree 212, peers 4, left page alive, out of the tree, 527 visuals, 0 peers, then collected
- ion-range: round 3, after: busy: 2.1 s, cpu 1055 ms, ui thread 950 ms, passes 0, frames 130 longest 16.6 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 1/1/1, gc pause 0.0 ms, heap 14.8 MB, tree 212, peers 4, left page alive, out of the tree, 619 visuals, 0 peers, then collected
- ion-input: round 3, after: busy: 2.1 s, cpu 1001 ms, ui thread 930 ms, passes 0, frames 131 longest 17.0 ms, default post 20/20 median 0.2 max 0.8 ms, background post 20/20 median 0.4 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.8 MB, tree 212, peers 4, left page alive, out of the tree, 576 visuals, 0 peers, then collected
- ion-textarea: round 3, after: busy: 2.1 s, cpu 1009 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 539 visuals, 0 peers, then collected
- ion-searchbar: round 3, after: busy: 2.1 s, cpu 995 ms, ui thread 940 ms, passes 0, frames 131 longest 16.5 ms, default post 20/20 median 0.3 max 1.0 ms, background post 20/20 median 0.5 max 7.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 175 visuals, 0 peers, then collected
- ion-input-otp: round 3, after: busy: 2.2 s, cpu 1010 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 0.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 188 visuals, 0 peers, then collected
- ion-segment: round 3, after: busy: 2.1 s, cpu 1013 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.3 max 8.1 ms, gc 1/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 418 visuals, 0 peers, then collected
- ion-tabs: round 3, after: busy: 2.1 s, cpu 1005 ms, ui thread 930 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 219 visuals, 0 peers, then collected
- ion-fab: round 3, after: busy: 2.3 s, cpu 1103 ms, ui thread 1000 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.4 max 8.5 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 116 visuals, 0 peers, then collected
- ion-item-sliding: round 3, after: busy: 2.1 s, cpu 1007 ms, ui thread 940 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 459 visuals, 0 peers, then collected
- ion-accordion: round 3, after: busy: 2.1 s, cpu 1004 ms, ui thread 930 ms, passes 0, frames 131 longest 16.2 ms, default post 20/20 median 0.2 max 0.3 ms, background post 20/20 median 0.4 max 8.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 234 visuals, 0 peers, then collected
- ion-breadcrumbs: round 3, after: busy: 2.1 s, cpu 1004 ms, ui thread 930 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.3 max 8.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 429 visuals, 0 peers, then collected
- ion-reorder: round 3, after: busy: 2.1 s, cpu 1046 ms, ui thread 970 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.6 ms, background post 20/20 median 0.5 max 7.4 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 572 visuals, 0 peers, then collected
- ion-refresher: round 3, after: busy: 2.1 s, cpu 1069 ms, ui thread 1010 ms, passes 0, frames 131 longest 17.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 368 visuals, 0 peers, then collected
- ion-infinite-scroll: round 3, after: busy: 2.1 s, cpu 993 ms, ui thread 930 ms, passes 0, frames 132 longest 17.3 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 340 visuals, 0 peers, then collected
- ion-picker: round 3, after: busy: 2.1 s, cpu 1014 ms, ui thread 950 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 7.0 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 120 visuals, 0 peers, then collected
- ion-toast: round 3, after: busy: 2.1 s, cpu 998 ms, ui thread 930 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 7.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-alert: round 3, after: busy: 2.1 s, cpu 1012 ms, ui thread 940 ms, passes 0, frames 129 longest 16.7 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 7.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 146 visuals, 0 peers, then collected
- ion-action-sheet: round 3, after: busy: 2.1 s, cpu 962 ms, ui thread 910 ms, passes 0, frames 128 longest 42.5 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 7.6 ms, gc 1/0/0, gc pause 0.0 ms, heap 15.3 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers
- ion-loading: round 3, after: busy: 2.1 s, cpu 1003 ms, ui thread 930 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.7 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 159 visuals, 0 peers, then collected
- ion-modal: round 3, after: busy: 2.2 s, cpu 1072 ms, ui thread 990 ms, passes 0, frames 132 longest 17.8 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 169 visuals, 0 peers, then collected
- ion-popover: round 3, after: busy: 2.1 s, cpu 1080 ms, ui thread 1000 ms, passes 0, frames 132 longest 16.4 ms, default post 20/20 median 0.2 max 0.9 ms, background post 20/20 median 0.3 max 1.1 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 133 visuals, 0 peers, then collected
- ion-menu: round 3, after: busy: 2.1 s, cpu 1029 ms, ui thread 960 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 7.2 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-select: round 3, after: busy: 2.1 s, cpu 1023 ms, ui thread 940 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 9.3 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 518 visuals, 0 peers, then collected
- ion-datetime: round 3, after: busy: 2.4 s, cpu 1263 ms, ui thread 1150 ms, passes 0, frames 132 longest 16.3 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.3 max 8.7 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.7 MB, tree 212, peers 4, left page alive, out of the tree, 3791 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-back-button: round 3, after: busy: 2.1 s, cpu 1011 ms, ui thread 940 ms, passes 0, frames 130 longest 16.8 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 212 visuals, 0 peers, then collected
- ion-app: round 3, after: busy: 2.1 s, cpu 1013 ms, ui thread 940 ms, passes 0, frames 130 longest 16.2 ms, default post 20/20 median 0.2 max 0.6 ms, background post 20/20 median 0.4 max 7.5 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 530 visuals, 0 peers, then collected
- typography: round 3, after: busy: 2.1 s, cpu 1019 ms, ui thread 940 ms, passes 0, frames 131 longest 16.7 ms, default post 20/20 median 0.3 max 0.6 ms, background post 20/20 median 0.4 max 0.9 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 77 visuals, 0 peers, then collected
- ion-split-pane: round 3, after: busy: 2.1 s, cpu 1012 ms, ui thread 950 ms, passes 0, frames 130 longest 16.7 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/1/1, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 260 visuals, 0 peers, then collected
- ion-datetime-button: round 3, after: busy: 2.3 s, cpu 1181 ms, ui thread 1090 ms, passes 0, frames 131 longest 16.4 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.5 max 7.6 ms, gc 1/3/3, gc pause 0.0 ms, heap 14.6 MB, tree 212, peers 4, left page alive, out of the tree, 994 visuals, 0 peers, its scrollers changed 0 times, then collected
- ion-nav: round 3, after: busy: 2.1 s, cpu 985 ms, ui thread 910 ms, passes 0, frames 131 longest 17.2 ms, default post 20/20 median 0.3 max 0.5 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/0/0, gc pause 0.0 ms, heap 15.7 MB, tree 212, peers 4, left page gone
- datetime-month: round 3, check: 0 frames asked for, page collected, background post 0.2 ms before and 0.3 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month: round 3, after: busy: 2.1 s, cpu 1027 ms, ui thread 970 ms, passes 0, frames 131 longest 16.4 ms, default post 20/20 median 0.2 max 0.5 ms, background post 20/20 median 0.4 max 8.6 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page gone
- datetime-x2: round 3, after: busy: 2.3 s, cpu 1086 ms, ui thread 990 ms, passes 0, frames 130 longest 16.3 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 0.6 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 1458 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4: round 3, after: busy: 2.3 s, cpu 1133 ms, ui thread 1020 ms, passes 0, frames 125 longest 72.4 ms, default post 19/19 median 0.2 max 65.8 ms, background post 19/19 median 0.4 max 65.9 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 2261 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-month-grid: round 3, check: 0 frames asked for, page collected, background post 0.3 ms before and 0.3 ms after, accessibility off, touch exploration off, services: none, cpuset /top-app
- datetime-month-grid: round 3, after: busy: 2.1 s, cpu 961 ms, ui thread 900 ms, passes 0, frames 131 longest 17.9 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.3 max 0.6 ms, gc 0/0/0, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page gone
- datetime-x2-grid: round 3, after: busy: 2.3 s, cpu 1102 ms, ui thread 1000 ms, passes 0, frames 130 longest 16.7 ms, default post 20/20 median 0.2 max 0.4 ms, background post 20/20 median 0.4 max 7.2 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.4 MB, tree 212, peers 4, left page alive, out of the tree, 590 visuals, 0 peers, its scrollers changed 0 times, then collected
- datetime-x4-grid: round 3, after: busy: 2.3 s, cpu 1185 ms, ui thread 1100 ms, passes 0, frames 131 longest 16.6 ms, default post 20/20 median 0.3 max 0.4 ms, background post 20/20 median 0.4 max 8.2 ms, gc 0/3/3, gc pause 0.0 ms, heap 14.5 MB, tree 212, peers 4, left page alive, out of the tree, 1156 visuals, 0 peers, its scrollers changed 0 times, then collected


## #350: lookups in the app

| Lookup (best of rounds) | Merged | Flattened | Flattened / merged |
|---|---:|---:|---:|
| a string key that isn't there | 0.855 us |  |  |
| typeof(Border) | 0.762 us |  |  |
| Avonic.BreadcrumbCollapsedIndicator (first file, Controls/AvonicBreadcrumb.axaml) | 0.438 us |  |  |
| Avonic.Item.Background (middle file, Tokens/Item.axaml) | 0.426 us |  |  |
| Avonic.Buttons.Md.ButtonBorderRadius (last file, Tokens/Toolbar.axaml) | 0.441 us |  |  |
| Avonic.Color.PrimaryBrush (Tokens/Colors.axaml) | 0.428 us |  |  |
| 10000 plain elements attached and laid out | 963.3 ms |  |  |

- lookup-off: lookup: 10000 plain elements attached and laid out, best 963.3 ms, median 974.4 ms, over 7 rounds

## #351: allocations on main

| Probe | Time | UI thread | Rate | All threads | GC 0/1/2 | Native | Frames | > 16.7 ms | > 33 ms | Note |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| spinner none x0, 10.0 s |  | 0.39 MB | 40.0 KB/s | 0.39 MB | 0/0/0 | -0.01 MB | 626 | 1 | 0 |  |
| spinner circular x1, 10.0 s |  | 2.98 MB | 304.8 KB/s | 7.60 MB | 1/0/0 | +0.12 MB | 1202 | 0 | 0 |  |
| spinner circular x4, 10.0 s |  | 5.94 MB | 608.5 KB/s | 11.47 MB | 2/0/0 | +0.02 MB | 1201 | 1 | 0 |  |
| spinner circular x16, 10.0 s |  | 17.73 MB | 1814.3 KB/s | 26.83 MB | 6/0/0 | +0.02 MB | 1195 | 4 | 0 |  |
| spinner crescent x1, 10.0 s |  | 3.13 MB | 320.2 KB/s | 7.62 MB | 1/0/0 | -0.02 MB | 1200 | 1 | 0 |  |
| spinner crescent x4, 10.0 s |  | 6.53 MB | 668.7 KB/s | 11.52 MB | 2/0/0 | -0.01 MB | 1200 | 2 | 0 |  |
| spinner crescent x16, 10.0 s |  | 20.25 MB | 2072.8 KB/s | 27.31 MB | 6/0/0 | -0.01 MB | 1199 | 2 | 0 |  |
| visibility x1000, 0 spinners, round 1 | 4.81 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | +0.01 MB |  |  |  |  |
| visibility x1000, 0 spinners, round 2 | 4.80 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | +0.00 MB |  |  |  |  |
| visibility x1000, 0 spinners, round 3 | 8.20 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | +0.00 MB |  |  |  |  |
| visibility x1000, 16 spinners, round 1 | 4.80 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | -0.00 MB |  |  |  |  |
| visibility x1000, 16 spinners, round 2 | 4.17 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | +0.02 MB |  |  |  |  |
| visibility x1000, 16 spinners, round 3 | 11.51 ms | 0.06 MB |  | 0.07 MB | 0/0/0 | +0.00 MB |  |  |  |  |
| accordion x10, round 1, 100 changes | 20.0 ms | 0.49 MB | 4.9 KB | 0.50 MB | 0/0/0 | +0.06 MB |  |  |  |  |
| accordion x10, round 2, 100 changes | 4.2 ms | 0.47 MB | 4.8 KB | 0.47 MB | 0/0/0 | +0.00 MB |  |  |  |  |
| accordion x100, round 1, 100 changes | 108.5 ms | 18.42 MB | 188.3 KB | 18.42 MB | 4/0/0 | +0.00 MB |  |  |  |  |
| accordion x100, round 2, 100 changes | 101.5 ms | 18.39 MB | 188.3 KB | 18.39 MB | 4/0/0 | +0.00 MB |  |  |  |  |
| menu swipe, round 1, 300 moves | 2539 ms | 2.37 MB | 8.1 KB | 3.64 MB | 0/0/0 | +2.36 MB | 300 | 4 | 2 | swiping yes, opened yes |
| menu swipe, round 2, 300 moves | 2425 ms | 1.84 MB | 6.3 KB | 3.10 MB | 0/0/0 | +0.16 MB | 301 | 0 | 0 | swiping yes, opened yes |
| menu swipe, round 3, 300 moves | 2424 ms | 1.84 MB | 6.3 KB | 3.10 MB | 0/0/0 | +0.35 MB | 300 | 0 | 0 | swiping yes, opened yes |

## #346: 20 avatars and 20 thumbnails of 4000 x 3000 JPEGs

| Moment | Managed (after a collection) | Native heap (app) | meminfo Native Heap | meminfo Graphics | meminfo TOTAL PSS |
|---|---:|---:|---:|---:|---:|
| round 1, before, full size | 9.33 MB | 67.51 MB | 55.5 MB | 71.4 MB | 196.4 MB |
| round 1, before, decode to size | 9.32 MB | 67.92 MB | 55.6 MB | 71.4 MB | 201.5 MB |
| round 1, loaded, full size | 33.02 MB | 1901.42 MB | 1907.2 MB | 94.0 MB | 2080.9 MB |
| round 1, loaded, decode to size | 33.02 MB | 76.03 MB | 94.7 MB | 110.5 MB | 321.9 MB |
| round 1, left, full size | 32.59 MB | 1901.46 MB | 1907.2 MB | 94.0 MB | 2083.8 MB |
| round 1, left, decode to size | 32.59 MB | 76.06 MB | 94.7 MB | 110.5 MB | 321.9 MB |
| round 2, before, full size | 29.48 MB | 70.26 MB | 56.3 MB | 94.0 MB | 228.2 MB |
| round 2, before, decode to size | 29.48 MB | 71.35 MB | 60.9 MB | 110.5 MB | 286.5 MB |
| round 2, loaded, full size | 33.04 MB | 1901.51 MB | 1912.0 MB | 104.2 MB | 2096.8 MB |
| round 2, loaded, decode to size | 33.04 MB | 76.21 MB | 96.4 MB | 112.8 MB | 326.0 MB |
| round 2, left, full size | 32.40 MB | 1901.51 MB | 1912.0 MB | 104.2 MB | 2096.8 MB |
| round 2, left, decode to size | 29.30 MB | 71.61 MB | 61.0 MB | 112.8 MB | 289.4 MB |
| round 1, left, purged, full size |  |  | 56.3 MB | 94.0 MB | 228.2 MB |
| round 1, left, purged, decode to size |  |  | 60.9 MB | 110.5 MB | 286.5 MB |
| round 2, left, purged, full size |  |  | 56.2 MB | 104.2 MB | 238.9 MB |
| round 2, left, purged, decode to size |  |  | 57.1 MB | 112.8 MB | 285.5 MB |

- img-off: round 1, every picture loaded: 40 loaded, 0 failed, 40 started of 40, all within 1790 ms of the page, each from its start to its did-load median 796 ms, min 284, max 1637 ms, decode-to-size off
- img-off: round 2, every picture loaded: 40 loaded, 0 failed, 40 started of 40, all within 955 ms of the page, each from its start to its did-load median 528 ms, min 141, max 801 ms, decode-to-size off
- img-on: round 1, every picture loaded: 40 loaded, 0 failed, 40 started of 40, all within 723 ms of the page, each from its start to its did-load median 415 ms, min 297, max 549 ms, decode-to-size on (library)
- img-on: round 2, every picture loaded: 40 loaded, 0 failed, 40 started of 40, all within 480 ms of the page, each from its start to its did-load median 270 ms, min 132, max 376 ms, decode-to-size on (library)
