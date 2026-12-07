namespace WebAPI.Data;

internal static class VinhKhanhContent
{
    internal sealed record Stop(string Name, string Address, double Latitude, double Longitude,
        int RadiusMeters, string Description, string[] Narrations);

    internal const string AreaName = "Phố ẩm thực Vĩnh Khánh";
    internal const string AreaProvince = "Thành phố Hồ Chí Minh";
    internal const string AreaCategory = "pho_am_thuc";
    internal const string AreaAddress = "Đường Vĩnh Khánh, Quận 4, TP.HCM";
    // Same radius as the food-street import uses for a street.
    internal const int AreaRadiusMeters = 80;
    internal const string AreaDescription = "Phố ốc và hải sản ở Quận 4, đông khách nhất vào buổi chiều tối.";

    // Narration order is vi, en, zh, ja, ko, fr.
    internal static readonly string[] AreaNarrations =
    [
        "Chào mừng bạn đến phố ẩm thực Vĩnh Khánh ở Quận 4. Con phố nổi tiếng với những quán ốc, hải sản và đồ nướng nằm san sát nhau, đông khách nhất vào buổi chiều tối. Hãy đi bộ dọc phố và dừng lại ở từng quán để nghe giới thiệu.",
        "Welcome to Vĩnh Khánh food street in District 4. The street is known for its snail, seafood and grill spots standing side by side, and it is busiest in the evening. Walk along it and stop at each place to hear its story.",
        "欢迎来到第四郡的永庆美食街。这条街以一家挨着一家的螺类、海鲜和烧烤店而闻名，傍晚和晚上最热闹。沿街慢慢走，在每家店前停下来听听介绍吧。",
        "4区のヴィンカイン・グルメ通りへようこそ。巻き貝、魚介、炭火焼きの店が軒を連ねることで知られ、夕方から夜がいちばんにぎわいます。通りを歩きながら、一軒ごとに立ち止まって案内を聞いてみましょう。",
        "4군의 빈카인 먹자골목에 오신 것을 환영합니다. 바다달팽이, 해산물, 구이 가게가 나란히 늘어선 거리로 유명하며 저녁 무렵에 가장 붐빕니다. 거리를 따라 걸으며 가게마다 멈춰 소개를 들어 보세요.",
        "Bienvenue dans la rue gourmande Vĩnh Khánh, dans le 4e arrondissement. Elle est connue pour ses échoppes d’escargots, de fruits de mer et de grillades, serrées les unes contre les autres et très animées en soirée. Remontez la rue et arrêtez-vous à chaque adresse pour écouter sa présentation.",
    ];

    // Walking order and approximate coordinates from the D1 Vĩnh Khánh research.
    // Narration order is vi, en, zh, ja, ko, fr.
    internal static readonly Stop[] Stops =
    [
        new("Quán Ốc Vũ", "37 Vĩnh Khánh, Phường 8, Quận 4, TP.HCM", 10.7615, 106.7022, 25,
            "Quán Ốc Vũ nằm gần đầu tuyến phố Vĩnh Khánh với mức giá bình dân, phục vụ nhanh nhẹn. Quán thu hút đông đảo học sinh, sinh viên và người dân địa phương vào mỗi buổi chiều tối.",
            [
                "Nếu bạn bắt đầu khám phá phố ẩm thực từ đoạn đầu đường, Quán Ốc Vũ tại số 37 Vĩnh Khánh là lựa chọn rất đáng thử. Quán mang đậm phong cách ăn vặt đường phố Sài Gòn với mức giá bình dân và phục vụ nhanh chóng. Từ khoảng ba giờ chiều, bếp lửa tại đây đã bắt đầu đỏ rực để phục vụ thực khách những đĩa ốc xào, hải sản nướng thơm phức. Đây là điểm khởi đầu nhẹ nhàng trước khi bạn đi sâu vào khu phố ẩm thực sầm uất.",
                "If you’re starting at the beginning of the food street, Quán Ốc Vũ at 37 Vĩnh Khánh makes a good first stop. It serves Saigon street snacks at everyday prices, and the food comes out quickly. From around three in the afternoon, the kitchen fires up to cook plates of stir-fried snails and fragrant grilled seafood. Share a plate while it’s hot, then carry on into the busier stretch of the street.",
                "如果你从美食街的起点开始逛，可以先到永庆街37号的Quán Ốc Vũ。这里主打西贡街头小吃，价格亲民，上菜也麻利。下午三点左右，炉火就陆续烧旺了，厨房开始为客人炒螺、烤海鲜，香味顺着街道飘散开来。刚到这里，不妨先和同伴分着吃一盘热乎乎的炒螺，再尝几口刚烤好的海鲜。",
                "グルメ街の入口から歩き始めるなら、ヴィンカイン通り37番地のQuán Ốc Vũに立ち寄ってみましょう。手ごろな値段で、注文してから料理が出てくるのも早く、サイゴンらしい気軽な屋台の味を楽しめます。午後3時ごろになると厨房に火が入り、巻き貝の炒め物や焼き立ての魚介の香りが通りに漂い始めます。それから通りの奥へ。",
                "먹자골목 입구에서부터 둘러볼 계획이라면 빈카인 거리 37번지의 꽌옥부에서 시작해 보세요. 부담 없는 가격에 음식도 빨리 나와 사이공 길거리 간식의 정취를 가볍게 느끼기 좋은 곳입니다. 오후 세 시쯤이면 주방에 불이 켜지고 손님에게 내어 줄 바다달팽이 볶음과 해산물 구이의 고소한 냄새가 거리로 퍼집니다. 막 나온 볶음이나 구이 한 접시를 일행과 뜨거울 때 나눠 보세요. 입구 쪽에서 이렇게 간단히 맛을 본 뒤에는 가게와 사람들로 한층 더 북적이는 먹자골목 안쪽으로 천천히 걸어가면 됩니다.",
                "Si vous commencez la balade à l’entrée de la rue gourmande, arrêtez-vous chez Quán Ốc Vũ, au numéro 37. On y retrouve l’esprit de la cuisine de rue saïgonnaise, avec des prix abordables et un service rapide. Vers trois heures de l’après-midi, les fourneaux s’allument et les premières assiettes d’escargots sautés et de fruits de mer grillés sortent de la cuisine. Partagez une assiette bien chaude avant de poursuivre vers la partie la plus animée de la rue.",
            ]),
        new("Chilli - Lẩu Nướng Tự Chọn", "232 Vĩnh Khánh, Phường 10, Quận 4, TP.HCM", 10.7606, 106.7036, 25,
            "Chilli nổi bật với mô hình lẩu nướng tự chọn có mức giá hợp lý, phù hợp với giới trẻ và sinh viên. Thực đơn tại đây đa dạng từ thịt nướng tẩm ướp đậm đà đến các món hải sản sốt Thái bắt vị.",
            [
                "Rời các quán ốc truyền thống, mời bạn đổi vị tại Chilli - Lẩu Nướng Tự Chọn ở số 232 Vĩnh Khánh. Quán rất được lòng các bạn trẻ nhờ hình thức tự chọn đồ nướng phong phú và mức giá dễ chịu. Bạn có thể tự tay lựa chọn các xiên thịt tẩm ướp đậm đà, set hàu nướng béo ngậy hay các món hải sản sốt Thái chua cay hấp dẫn. Không gian trẻ trung, rộn ràng tiếng xèo xèo trên bếp than khiến bữa tối của bạn thêm phần thú vị.",
                "For a change from the traditional snail restaurants, try Chilli at 232 Vĩnh Khánh, where you choose what goes on the grill. The variety and affordable prices make it popular with younger diners. Pick out some well-marinated meat skewers, order a platter of grilled oysters, or try seafood in a tangy, spicy Thai-style sauce. Between the lively tables and the sizzle of food on the charcoal grill, dinner here has a rhythm of its own.",
                "吃过传统螺店之后，可以到永庆街232号的Chilli换换口味。这家店的火锅和烧烤都可以按自己的喜好挑选，菜品多、价格实惠，尤其受年轻食客欢迎。你可以自己挑几串腌得入味的肉，再配一份肥美的烤生蚝；喜欢酸辣口味的话，也可以点一盘拌泰式酱汁的海鲜。晚上店里热闹得很，炭火上的食物滋滋作响。",
                "巻き貝の店が続いたら、ヴィンカイン通り232番地のChilliで少し趣向を変えましょう。鍋や炭火焼きの具材を自分で選べる店で、種類が豊富で値段も手ごろなため、若いお客さんに人気です。しっかり下味をつけた肉の串や、ふっくらした焼きガキの盛り合わせはいかがでしょう。酸味と辛みのあるタイ風ソースをからめた魚介もあります。炭火がはぜる店内でどうぞ。",
                "전통적인 바다달팽이 요리 사이에 색다른 맛을 즐기고 싶다면 빈카인 거리 232번지의 칠리에 들러 보세요. 구이와 전골 재료를 취향대로 고를 수 있고 가격도 부담이 적어 젊은 손님들에게 인기가 많습니다. 양념이 잘 밴 고기 꼬치를 직접 고르고 통통한 굴 구이 한 접시를 곁들여 보세요. 새콤하고 매콤한 맛이 당긴다면 태국식 소스를 버무린 해산물도 좋습니다. 활기찬 가게에서 숯불 위로 음식이 지글지글 익는 소리를 들으며 일행과 함께 고른 재료를 하나씩 구워 먹는 재미가 있습니다.",
                "Après les échoppes d’escargots, changez de saveurs chez Chilli, au 232 de la rue Vĩnh Khánh. On y choisit ses grillades et ses ingrédients pour le pot-au-feu. Le choix et les prix abordables attirent une clientèle jeune. Composez votre repas avec des brochettes de viande marinée, des huîtres grillées ou des fruits de mer nappés d’une sauce thaïe acidulée et relevée. Autour des tables animées, on entend les grillades grésiller sur les braises.",
            ]),
        new("Ốc Đào II", "232/123 Vĩnh Khánh, Phường 10, Quận 4, TP.HCM", 10.7602, 106.7041, 25,
            "Ốc Đào II là chi nhánh của thương hiệu Ốc Đào nổi tiếng tại TP.HCM, nằm trong khu vực đường Vĩnh Khánh. Quán giữ được chất lượng món ăn ổn định với nhiều loại ốc tươi và nước chấm đặc trưng.",
            [
                "Nằm nép mình trong con hẻm tại số 232/123 Vĩnh Khánh là Ốc Đào II, chi nhánh của một trong những thương hiệu ốc lâu đời tại Sài Gòn. Dù không nằm ngay mặt tiền lớn, quán vẫn luôn tấp nập khách quen tìm đến thưởng thức. Thực đơn tại đây nổi bật với các món ốc xào bơ tỏi, rang me chua ngọt và nhiều loại hải sản tươi ngon. Nếu bạn muốn tìm một góc thưởng thức ốc chuẩn vị Sài Gòn, Ốc Đào II là điểm dừng chân không nên bỏ lỡ.",
                "Tucked down an alley at 232/123 Vĩnh Khánh is Ốc Đào II, a branch of a long-established Saigon snail restaurant. It sits away from the main street, but regulars still find their way here for plates of freshly cooked seafood. Try the snails tossed in garlic butter or the sweet-and-sour tamarind stir-fry. This little side-street stop is a good place to taste the way Saigon cooks make a simple plate of snails so flavorful.",
                "永庆街232/123号的小巷里藏着一家Ốc Đào II，是西贡老牌螺店的分店。虽然门面不在大街上，熟客还是常常拐进巷子里来吃海鲜。菜单上有蒜香黄油炒螺、酸甜开胃的罗望子炒螺，还有各式新鲜海味。穿过街边的喧闹，在这条小巷坐下来趁热尝几口，便能吃到颇有西贡风味的一餐。",
                "ヴィンカイン通り232/123番地の路地に入ると、サイゴンで長く親しまれてきた巻き貝料理店の支店、Ốc Đào IIがあります。大通りに面していませんが、魚介料理を目当てに常連客が足を運びます。香ばしいガーリックバター炒めや、タマリンドで甘酸っぱく仕上げた貝の炒め物が人気です。ほかにも新鮮な魚介がそろっています。熱いうちにどうぞ。",
                "빈카인 거리 232/123번지의 골목길로 들어서면 사이공에서 오랫동안 사랑받아 온 바다달팽이 전문점의 분점 옥다오 2호점이 있습니다. 큰길에 바로 붙어 있는 가게는 아니지만 신선한 해산물 요리를 맛보려는 단골들의 발길이 꾸준히 이어집니다. 마늘 버터에 볶아 고소한 바다달팽이나 타마린드로 새콤달콤하게 볶은 바다달팽이가 대표 메뉴입니다. 그 밖에도 골라 먹을 만한 해산물 요리가 여럿 있습니다. 번화한 거리에서 한 걸음 들어온 이곳에 앉아 일행과 요리를 따뜻할 때 나누면서 사이공식 바다달팽이의 깊은 맛을 느껴 보세요.",
                "Au fond d’une ruelle, au 232/123 de la rue Vĩnh Khánh, se trouve Ốc Đào II, une succursale d’une enseigne saïgonnaise connue de longue date pour ses escargots de mer. Même à l’écart de la rue principale, les habitués y viennent régulièrement pour les fruits de mer frais. Essayez les escargots sautés au beurre à l’ail ou cuisinés au tamarin, à la fois doux et acidulés. C’est une belle halte pour goûter à la cuisine de Saïgon.",
            ]),
        new("Quán Ốc Thảo", "383 Vĩnh Khánh, Phường 8, Quận 4, TP.HCM", 10.7598, 106.7049, 25,
            "Quán Ốc Thảo nổi tiếng với thực đơn hải sản tươi sống đa dạng và cách chế biến đậm đà hương vị miền Nam. Đây là địa điểm quen thuộc của nhiều nhóm bạn và gia đình mỗi dịp ghé phố Vĩnh Khánh.",
            [
                "Tiếp theo hành trình, mời bạn ghé thăm Quán Ốc Thảo ở số 383 Vĩnh Khánh. Quán được thực khách yêu thích nhờ nguồn hải sản tươi sống và thực đơn phong phú bậc nhất con phố. Món tủ ở đây là ốc len xào dừa béo thơm, ốc hương rang muối giòn rụm và hàu nướng mỡ hành nóng hổi. Ngồi giữa không gian sôi động của Quận 4, thưởng thức từng đĩa ốc nóng cùng nước chấm pha vừa miệng chắc chắn sẽ làm hài lòng cả những thực khách khó tính nhất.",
                "Next up is Quán Ốc Thảo at 383 Vĩnh Khánh. Diners come for the fresh seafood and one of the most varied menus on the street. Try the sea snails simmered in fragrant coconut milk, the crisp salt-fried snails, or the grilled oysters topped with scallion oil. The seafood arrives hot, ready to dip into the house sauce. Take a seat in the middle of the bustle and enjoy a leisurely taste of District 4.",
                "接下来到永庆街383号的Quán Ốc Thảo。这家店因为海鲜新鲜、菜式丰富，深受街坊和食客喜爱。招牌菜有散发椰奶香气的椰汁炒海螺、咸香爽口的盐炒香螺，还有烤得热腾腾、淋上葱油的生蚝。几样海鲜一上桌，记得趁热蘸一点店里的调味汁。坐在第四郡的热闹街边，看人来人往，和同伴慢慢分着吃。",
                "次はヴィンカイン通り383番地のQuán Ốc Thảoです。新鮮な魚介と、この通りでも指折りの豊富な品ぞろえで人気を集めています。名物はココナッツミルクで加熱した巻き貝、歯ごたえのいい塩炒めの貝、ねぎ油をかけた熱々の焼きガキです。4区のにぎやかな通りを行き交う人を眺めながら、仲間と一皿ずつ分け合って、地元らしい海鮮料理をゆっくり味わってみてください。",
                "이어서 빈카인 거리 383번지의 꽌옥타오로 가 볼까요? 신선한 해산물과 거리에서도 손꼽힐 만큼 다양한 메뉴 덕분에 많은 손님이 찾는 곳입니다. 고소한 코코넛 밀크에 볶은 바다달팽이와 씹는 맛이 좋은 소금 볶음이 이 집의 대표 메뉴입니다. 뜨거운 굴에 향긋한 파기름을 얹은 구이도 맛보세요. 김이 나는 해산물이 나오면 가게에서 내어 주는 소스에 살짝 찍어 먹어 보세요. 사람들로 북적이는 4군의 거리 한가운데 앉아 일행과 여러 접시를 나누면 각 요리의 매력을 조금씩 느낄 수 있습니다.",
                "Notre prochaine halte est Quán Ốc Thảo, au 383 de la rue Vĩnh Khánh. On y vient pour la fraîcheur des fruits de mer et pour sa carte, l’une des plus variées de la rue. Essayez les escargots de mer au lait de coco, ceux sautés au sel et les huîtres grillées à l’huile de ciboule. Servez-vous pendant que les plats sont chauds, avec un peu de sauce maison, au milieu de l’animation du quartier.",
            ]),
        new("Quán Hỏa", "410 Vĩnh Khánh, Phường 8, Quận 4, TP.HCM", 10.7595, 106.7053, 25,
            "Quán Hỏa là địa điểm chuyên các món nướng bình dân nằm ngay trên trục đường chính Vĩnh Khánh. Quán thu hút thực khách nhờ hương vị nướng thơm lừng và không khí ngồi vỉa hè đặc trưng của Quận 4.",
            [
                "Đi dọc theo trục đường Vĩnh Khánh đến số 410, bạn sẽ bắt gặp Quán Hỏa với mùi đồ nướng thơm phức lan tỏa cả góc phố. Quán chuyên phục vụ các món nướng bình dân, được tẩm ướp vừa vặn và nướng trực tiếp trên bếp than hồng. Ngồi thưởng thức đồ nướng nóng hổi giữa dòng người qua lại nhộn nhịp là một nét rất riêng của ẩm thực đêm Quận 4. Đây là điểm dừng chân lý tưởng để bạn lai rai cùng bạn bè.",
                "Follow Vĩnh Khánh to number 410 and you’ll catch the smell of Quán Hỏa’s charcoal grill as you approach. The restaurant serves affordable grilled dishes, seasoned before they go straight onto the glowing coals. Pull up a seat with friends and share a few bites while everything is still hot. Watching the evening crowd pass by as you eat at the edge of the sidewalk is part of what makes dinner in District 4 feel so distinctive.",
                "沿永庆街走到410号，远远就能闻到Quán Hỏa飘出的炭烤香气。店里做的是价格亲民的街头烧烤，食材先腌到入味，再直接架在红红的炭火上烤，端上桌时还热腾腾的。可以和朋友在路边找个座位，点上几样烤物，一边分着吃，一边看夜里来来往往的行人。",
                "ヴィンカイン通りを410番地まで歩くと、Quán Hỏaの炭火焼きの香りが漂ってきます。ここでは下味をつけた食材を赤くおこした炭火で焼き、手ごろな値段で出しています。友人と歩道沿いの席について、焼きたての料理をいくつか頼んでみましょう。夕食の途中で腰を落ち着け、仲間と語らうのにぴったりの一軒です。通りを眺めながらどうぞ。",
                "빈카인 거리를 따라 410번지에 가까워지면 꽌호아의 숯불 구이 냄새가 먼저 반겨 줍니다. 이곳에서는 양념이 알맞게 밴 재료를 붉게 달아오른 숯불 위에 바로 올려 굽고 부담 없는 가격에 내놓습니다. 친구들과 길가에 자리를 잡고 막 구운 요리 몇 가지를 따뜻할 때 나누어 드세요. 눈앞으로 저녁 거리를 오가는 사람들을 바라보며 숯불 향이 밴 음식을 먹다 보면 4군의 밤거리에서만 느낄 수 있는 분위기가 살아납니다. 일행과 천천히 이야기를 나누며 쉬어 가기에도 좋은 곳입니다.",
                "En arrivant au 410 de la rue Vĩnh Khánh, vous sentirez les grillades de Quán Hỏa avant même de voir le restaurant. La maison sert des plats abordables, assaisonnés puis grillés directement sur les braises. Installez-vous avec des amis en bord de trottoir et partagez quelques bouchées encore fumantes. Les passants défilent sous vos yeux et les odeurs du charbon se mêlent aux conversations. C’est un bon endroit pour prendre son temps et profiter de l’ambiance du quartier en soirée.",
            ]),
        new("Ốc Oanh", "534 Vĩnh Khánh, Phường 8, Quận 4, TP.HCM", 10.7592, 106.7058, 25,
            "Ốc Oanh là một trong những quán ốc nổi tiếng nhất trên phố ẩm thực Vĩnh Khánh và từng được cẩm nang Michelin ghi nhận. Quán có không gian rộng rãi, lúc nào cũng tấp nập thực khách đến thưởng thức hải sản tươi sống.",
            [
                "Chào mừng bạn đến với Ốc Oanh tại số 534 Vĩnh Khánh, điểm dừng chân biểu tượng của phố ẩm thực Quận 4. Từ một quán nhỏ ven đường, Ốc Oanh đã trở thành cái tên quen thuộc với thực khách Sài Gòn và du khách quốc tế. Đến đây, bạn nhất định phải thử bạch tuộc nướng sa tế cay thơm, ốc hương xào bơ tỏi béo ngậy hay càng ghẹ rang muối ớt đậm đà. Không khí nhộn nhịp cùng mùi hải sản nướng thơm lừng sẽ mang lại cho bạn trải nghiệm ẩm thực đường phố khó quên.",
                "Welcome to Ốc Oanh at 534 Vĩnh Khánh, one of District 4’s best-known street food stops. What began as a small roadside stall is now a familiar destination for Saigon diners and visitors from around the world. Try the spicy satay-grilled octopus, fragrant snails tossed in garlic butter, or crab claws fried with chili salt. With the buzz of the crowd and the smell of seafood on the grill, this is a memorable place to experience Saigon street food.",
                "欢迎来到永庆街534号的Ốc Oanh，这是第四郡美食街上颇有名气的一站。它从路边小摊做起，如今早已是西贡食客和海外游客熟悉的名字。可以点一份沙嗲烤章鱼，尝尝香辣的烤酱，再试试奶油蒜香炒香螺，或者来一盘辣椒盐炒蟹钳。烤架上的海鲜不断飘来香气，邻桌的谈笑声也此起彼伏。",
                "ヴィンカイン通り534番地のỐc Oanhへようこそ。4区のグルメ街を代表する一軒です。小さな屋台から始まり、今ではサイゴンの地元客にも海外からの旅行者にも親しまれています。サテで香ばしく焼いたピリ辛のタコに、ガーリックバターで炒めた巻き貝。唐辛子塩をきかせたワタリガニの爪もおすすめです。焼きたての香りが通りに漂います。",
                "빈카인 거리 534번지에 있는 옥오안에 오신 것을 환영합니다. 4군의 먹자골목을 대표하는 이곳은 작은 길가 노점에서 출발했습니다. 이제는 사이공 주민과 해외 여행객 모두에게 친숙한 이름이죠. 매콤한 사테 양념을 발라 구운 문어, 마늘 버터에 볶아 고소한 바다달팽이, 고추 소금으로 볶아 짭조름한 꽃게 집게발을 차례로 맛보세요. 갓 구운 해산물 냄새가 골목을 채우고 테이블마다 웃음소리가 이어집니다. 길가에 자리를 잡고 따뜻한 해산물 한 접시를 나누다 보면 사이공의 활기찬 길거리 음식 문화가 한층 가까이 느껴집니다.",
                "Bienvenue chez Ốc Oanh, au 534 de la rue Vĩnh Khánh, une adresse emblématique du quartier. Cette petite échoppe de rue est devenue un rendez-vous aussi bien pour les habitants de Saïgon que pour les visiteurs étrangers. Goûtez au poulpe grillé au saté, aux escargots de mer sautés au beurre à l’ail ou aux pinces de crabe au sel pimenté. Dans le brouhaha des conversations, les parfums des fruits de mer grillés rendent cette halte mémorable.",
            ]),
        new("Ớt Xiêm Quán", "568 Vĩnh Khánh, Phường 10, Quận 4, TP.HCM", 10.7588, 106.7064, 25,
            "Ớt Xiêm Quán sở hữu không gian rộng rãi, sạch sẽ, chuyên phục vụ các món nướng và món nhậu cay nồng đậm vị. Đây là điểm hẹn phù hợp cho các buổi tụ tập đông người vào buổi tối.",
            [
                "Điểm dừng chân cuối cùng trong hành trình là Ớt Xiêm Quán tại số 568 Vĩnh Khánh. Khác với nét bụi bặm của những hàng quán vỉa hè nhỏ, quán có không gian rộng rãi và sạch sẽ hơn, rất thích hợp cho các nhóm bạn đông người. Đúng như tên gọi, các món nướng và món nhậu tại đây mang hương vị cay nồng đặc trưng, kích thích vị giác. Kết thúc chuyến khám phá phố ẩm thực Vĩnh Khánh tại đây sẽ mang lại cho bạn một buổi tối trọn vẹn.",
                "Our final stop is Ớt Xiêm Quán at 568 Vĩnh Khánh. This roomy restaurant is a comfortable place to settle in with a larger group after visiting the smaller sidewalk stalls. Its name hints at the heat you’ll find in the grilled dishes and savory plates meant for sharing. Order a few for the table and enjoy the kick of chili as you bring your evening on Vĩnh Khánh to a close.",
                "这一趟的最后一站是永庆街568号的Ớt Xiêm Quán。一路逛过许多小小的路边摊，到这里可以找张宽敞些的桌子坐下来，和结伴同行的朋友围坐一桌。店名里就有辣椒，烤物和下酒菜也确实带着一股鲜明的辣劲，吃起来浓郁又开胃。逛了一晚的永庆美食街，在这里与朋友分吃几盘热菜，给这次散步收个尾。",
                "最後はヴィンカイン通り568番地のỚt Xiêm Quánです。ここまで歩道沿いの小さな店を巡ってきましたが、この店は席にゆとりがあり、大人数でも一緒に座って食事を楽しめます。店名に唐辛子が入っているとおり、焼き物やお酒に合う料理には、食欲をそそる辛みがきいています。ピリッとした味を楽しみながら、ヴィンカイン通りの食べ歩きをここで締めくくります。",
                "이번 산책의 마지막 목적지는 빈카인 거리 568번지의 엇시엠꽌입니다. 길가의 아담한 가게들을 둘러본 뒤 여유 있게 앉을 수 있는 곳으로, 일행이 많아도 함께 둘러앉아 식사하기 좋습니다. 이름에 고추가 들어가는 가게답게 구이와 여럿이 나눠 먹는 안주에는 입맛을 돋우는 매콤한 맛이 살아 있습니다. 마음에 드는 요리 몇 가지를 골라 식탁 가운데 놓고 친구들과 한입씩 나눠 보세요. 고추의 알싸한 맛을 천천히 즐기며 빈카인 먹자골목에서 보낸 저녁을 마무리하기에 좋은 자리입니다.",
                "Dernière halte chez Ớt Xiêm Quán, au 568 de la rue Vĩnh Khánh. Après les petites échoppes du trottoir, cette salle spacieuse permet de s’installer facilement à plusieurs autour d’une table. Le nom de l’établissement annonce la couleur. Le piment relève les grillades et les plats salés à partager autour d’un verre. Commandez-en quelques-uns pour la table et prenez le temps de savourer ces dernières bouchées pour terminer votre soirée rue Vĩnh Khánh.",
            ]),
    ];
}
