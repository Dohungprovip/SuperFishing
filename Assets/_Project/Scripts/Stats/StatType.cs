namespace FishingGame.Stats
{
    /// <summary>Tất cả chỉ số ảnh hưởng tới một lần câu.</summary>
    public enum StatType
    {
        BarSize,        // Độ dài thanh câu (0..1 so với chiều cao khung)
        ReelPower,      // Lực kéo thanh lên khi giữ nút
        BarGravity,     // Lực rơi của thanh khi thả nút
        CatchRate,      // Tốc độ đầy thanh tiến trình khi cá nằm trong thanh
        EscapeResist,   // Giảm tốc độ tụt tiến trình khi cá ra ngoài (0..1)
        FishSlow,       // Làm chậm chuyển động của cá (0..1)
        Luck,           // Tăng tỉ lệ cá hiếm và sự kiện tốt
        EventChance,    // Tỉ lệ xuất hiện sự kiện ngẫu nhiên mỗi lần kiểm tra

        // ---- tài nguyên tiêu hao (kiểu Keep Driving): dùng thì tụt, nghỉ thì hồi
        MaxEnergy,      // Năng lượng tối đa
        EnergyDrain,    // Năng lượng tốn mỗi giây khi giữ nút kéo
        EnergyRegen,    // Năng lượng hồi mỗi giây khi không kéo
        LineStrength,   // Độ căng dây tối đa: cá giằng ngoài thanh làm dây tụt, về 0 thì đứt
        BiteSpeed       // Cá cắn nhanh hơn (giảm thời gian chờ)
    }

    public enum ModifierType
    {
        Flat,       // Cộng thẳng
        Percent     // Nhân theo %, ví dụ 0.2 = +20%
    }
}
