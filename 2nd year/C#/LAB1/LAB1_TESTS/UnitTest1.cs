using Microsoft.VisualStudio.TestPlatform.TestHost;
using System;
using System.IO;
using Xunit;
using LAB1;
using Program = LAB1.Program;
namespace GeneticSearch.Tests
{
    public class ProgramTests
    {
        // ---------- RLDecoding ----------

        [Theory]
        [InlineData("3A", "AAA")]
        [InlineData("A2B", "ABB")]
        [InlineData("2AB3C", "AABCCC")]
        [InlineData("12M", "MMMMMMMMMMMM")]
        [InlineData("A", "A")]
        [InlineData("", "")]
        public void RLDecoding_DecodesRunsCorrectly(string input, string expected)
        {
            Assert.Equal(expected, Program.RLDecoding(input));
        }

        [Fact]
        public void RLDecoding_NumberAtEnd_IsAppendedAsText()
        {
            // по текущей логике число без последующего символа дописывается как строка
            Assert.Equal("A3", Program.RLDecoding("A3"));
        }

        [Fact]
        public void RLDecoding_ThreeLetterExampleFromLab()
        {
            // 1M2K3W -> MKKWWW
            Assert.Equal("MKKWWW", Program.RLDecoding("1M2K3W"));
        }

        // ---------- ComputeDifference ----------

        [Fact]
        public void ComputeDifference_SameLength_ReturnsHammingDistance()
        {
            Assert.Equal(2, Program.ComputeDifference("ABCD", "AXCY"));
        }

        [Fact]
        public void ComputeDifference_EqualStrings_ReturnsZero()
        {
            Assert.Equal(0, Program.ComputeDifference("MKWV", "MKWV"));
        }

        [Fact]
        public void ComputeDifference_DifferentLength_CountsLengthAsDiff()
        {
            Assert.Equal(3, Program.ComputeDifference("ABC", "ABCDEF"));
        }

        [Fact]
        public void ComputeDifference_CompletelyDifferent_ReturnsMaxLength()
        {
            Assert.Equal(3, Program.ComputeDifference("ABC", "XYZ"));
        }

        [Fact]
        public void ComputeDifference_EmptyAndNonEmpty()
        {
            Assert.Equal(4, Program.ComputeDifference("", "MKWV"));
        }

        // ---------- MostFrequent ----------

        [Fact]
        public void MostFrequent_SingleChar_ReturnsIt()
        {
            Program.MostFrequent("MMMM", out char aa, out int count);
            Assert.Equal('M', aa);
            Assert.Equal(4, count);
        }

        [Fact]
        public void MostFrequent_Tie_ReturnsFirstInAminoOrder()
        {
            // A и C по 3. aminoOrder = "ACDEFGHIKLMNPQRSTVWY", A идёт раньше -> выбирается A
            Program.MostFrequent("AAACCC", out char aa, out int count);
            Assert.Equal('A', aa);
            Assert.Equal(3, count);
        }

        [Fact]
        public void MostFrequent_DominantCharWins()
        {
            Program.MostFrequent("AACCAAAA", out char aa, out int count);
            Assert.Equal('A', aa);
            Assert.Equal(6, count);
        }

        // ---------- TryFindProtein ----------

        [Fact]
        public void TryFindProtein_ExistingProtein_ReturnsTrueAndData()
        {
            Program.ResetSequences();
            Program.AddSequenceForTest(new GeneticData("Hemoglobin", "Human", "MKWV"));
            Program.AddSequenceForTest(new GeneticData("Myoglobin", "Whale", "MKWY"));

            bool found = Program.TryFindProtein("Myoglobin", out var data);

            Assert.True(found);
            Assert.Equal("Myoglobin", data.Protein);
            Assert.Equal("Whale", data.Organism);
            Assert.Equal("MKWY", data.AminoAcids);
        }

        [Fact]
        public void TryFindProtein_MissingProtein_ReturnsFalseAndDefault()
        {
            Program.ResetSequences();
            Program.AddSequenceForTest(new GeneticData("Hemoglobin", "Human", "MKWV"));

            bool found = Program.TryFindProtein("Unknown", out var data);

            Assert.False(found);
            Assert.Null(data.Protein);   // default(GeneticData).Protein == null
            Assert.Null(data.Organism);
            Assert.Null(data.AminoAcids);
        }

        [Fact]
        public void TryFindProtein_EmptyDatabase_ReturnsFalse()
        {
            Program.ResetSequences();

            bool found = Program.TryFindProtein("Anything", out _);

            Assert.False(found);
        }

        // ---------- Интеграционный тест: ReadSequences + ExecuteCommands ----------

        [Fact]
        public void FullPipeline_ReadsSequencesAndWritesOutput()
        {
            Program.ResetSequences();

            string seqPath = Path.GetTempFileName();
            string cmdPath = Path.GetTempFileName();
            string outPath = Path.GetTempFileName();

            try
            {
                File.WriteAllLines(seqPath, new[]
                {
                    "Hemoglobin\tHuman\t1M1K1W1V",
                    "Myoglobin\tWhale\t1M1K1W1Y",
                    "Cytochrome\tCow\t1M3A",
                });

                File.WriteAllLines(cmdPath, new[]
                {
                    "search\t1M",          // M в начале у всех
                    "diff\tHemoglobin\tMyoglobin",
                    "mode\tCytochrome",
                    "search\tZZZ",         // заведомо нет
                });

                Program.ReadSequences(seqPath);
                Program.ExecuteCommands(cmdPath, outPath);

                string output = File.ReadAllText(outPath);

                Assert.Contains("search   M", output);
                Assert.Contains("Hemoglobin", output);
                Assert.Contains("Myoglobin", output);
                Assert.Contains("Cytochrome", output);
                Assert.Contains("NOT FOUND", output);
                Assert.Contains("diff   Hemoglobin   Myoglobin", output);
                Assert.Contains("mode   Cytochrome", output);
            }
            finally
            {
                File.Delete(seqPath);
                File.Delete(cmdPath);
                File.Delete(outPath);
                Program.ResetSequences();
            }
        }
    }
}