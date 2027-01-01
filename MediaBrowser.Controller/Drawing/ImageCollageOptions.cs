#nullable disable

using System.Collections.Generic;

#pragma warning disable CS1591

namespace MediaBrowser.Controller.Drawing
{
    public class ImageCollageOptions
    {
        /// <summary>
        /// Gets or sets the input paths.
        /// </summary>
        /// <value>The input paths.</value>
        public IReadOnlyList<string> InputPaths { get; set; }

        /// <summary>
        /// Gets or sets the output path.
        /// </summary>
        /// <value>The output path.</value>
        public string OutputPath { get; set; }

        /// <summary>
        /// Gets or sets the width.
        /// </summary>
        /// <value>The width.</value>
        public int Width { get; set; }

        /// <summary>
        /// Gets or sets the height.
        /// </summary>
        /// <value>The height.</value>
        public int Height { get; set; }

        /// <summary>
        /// Gets or sets the number of images to place side by side over the full height, each cropped to its column.
        /// </summary>
        /// <value>The number of columns, or 0 to choose the kind of collage by the aspect ratio.</value>
        public int Columns { get; set; }
    }
}
